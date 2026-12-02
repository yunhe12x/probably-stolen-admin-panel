using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AdminPanel
{
    /// <summary>
    /// 放大后的格子容器保持原来的显示尺寸，多出来的部分通过滚动查看，不再遮挡其它窗口。
    /// 做法：
    ///  1. 补丁 GameGridInventory.ValidateBackground：画背景时用真实尺寸，之后把对外报告的 widthPixels/heightPixels 改成显示尺寸，
    ///     于是外层窗口按原尺寸排版；
    ///  2. 把格子的根节点（handler）在 Unity 层级里挪进一个带 RectMask2D 的视口，靠平移 handler 实现滚动。
    ///     游戏自己的逻辑父子关系（TreeNodeRender.parent）不变；放置判定用世界坐标，所以滚动后拖放位置依旧正确；
    ///     RectMask2D 同时屏蔽了被裁掉部分的鼠标点击。
    /// 滚轮 = 上下滚动，Shift+滚轮 = 左右滚动，也可以拖动右侧/底部的滚动条。
    /// </summary>
    public static class ScrollGrid
    {
        public static readonly Flag Enabled = new Flag("scroll_grid", Loc.T("放大的容器改为滚动显示"), Loc.T("放大后的容器窗口保持原版大小，多出的格子用滚轮（上下）/Shift+滚轮（左右）或拖动滚动条查看，不会再遮住其它窗口。关闭后恢复为整个窗口随格子一起变大。"), true);

        const int Bar = 6;   // 滚动条粗细（UI 像素）
        const int Gap = 2;

        class View
        {
            public GameGridInventory Grid;
            public int DispW, DispH;          // 显示格数
            public int ScrollX, ScrollY;      // 当前滚动（格）
            public RectTransform Viewport, Bars, VTrack, VThumb, HTrack, HThumb;
            public int DragAxis = -1;         // 0 = 竖 1 = 横
        }

        static readonly Dictionary<GameGridInventory, View> views = new Dictionary<GameGridInventory, View>();

        static int G => UISettings.current.gridSize;

        // ---------------- 注册 ----------------

        /// <summary>让该格子以 dispW×dispH 的大小显示；格子不大于显示尺寸时取消滚动。</summary>
        public static void Set(GameGridInventory grid, int dispW, int dispH)
        {
            if (grid?.inventoryShape == null) return;
            int w = grid.inventoryShape.width, h = grid.inventoryShape.height;
            bool need = Enabled && dispW > 0 && dispH > 0 && (w > dispW || h > dispH);
            if (!need) { Remove(grid); return; }
            dispW = Math.Min(dispW, w); dispH = Math.Min(dispH, h);
            if (views.TryGetValue(grid, out View v) && v.DispW == dispW && v.DispH == dispH) return;
            if (v == null) { v = new View { Grid = grid }; views[grid] = v; }
            v.DispW = dispW; v.DispH = dispH;
            Relayout(grid);
        }

        public static void Remove(GameGridInventory grid)
        {
            if (grid == null || !views.TryGetValue(grid, out View v)) return;
            views.Remove(grid);
            try
            {
                if (v.Viewport != null)
                {
                    RectTransform h = grid.handler?.rectTransform;
                    if (h != null && h.parent == v.Viewport)
                    {
                        h.SetParent(v.Viewport.parent, false);
                        h.SetSiblingIndex(v.Viewport.GetSiblingIndex());
                        h.anchoredPosition = Vector2.zero;
                    }
                    UnityEngine.Object.Destroy(v.Viewport.gameObject);
                }
                if (v.Bars != null) UnityEngine.Object.Destroy(v.Bars.gameObject);
            }
            catch { }
            Relayout(grid);
        }

        public static void Clear()
        {
            foreach (var g in new List<GameGridInventory>(views.Keys)) Remove(g);
        }

        /// <summary>重新计算格子与外层窗口的尺寸。</summary>
        static void Relayout(GameGridInventory grid)
        {
            // 开局时界面可能还没建好，此时重排会抛空引用；之后每 2 秒的套用会再次重排，所以这里静默忽略
            try
            {
                grid.Validate();
                grid.handler?.FindParentWindow()?.Validate();
            }
            catch { }
        }

        // ---------------- 补丁 ----------------
        // 背景按真实尺寸绘制；绘制完成后对外报告显示尺寸
        static readonly System.Reflection.MethodInfo setW = AccessTools.PropertySetter(typeof(GameGridInventory), "widthPixels");
        static readonly System.Reflection.MethodInfo setH = AccessTools.PropertySetter(typeof(GameGridInventory), "heightPixels");

        internal static void BeforeBackground(GameGridInventory grid)
        {
            if (!views.ContainsKey(grid) || grid.inventoryShape == null) return;
            setW.Invoke(grid, new object[] { grid.inventoryShape.width * G });
            setH.Invoke(grid, new object[] { grid.inventoryShape.height * G });
        }

        internal static void AfterBackground(GameGridInventory grid)
        {
            if (!views.TryGetValue(grid, out View v) || grid.inventoryShape == null) return;
            bool vBar = grid.inventoryShape.height > v.DispH, hBar = grid.inventoryShape.width > v.DispW;
            setW.Invoke(grid, new object[] { v.DispW * G + (vBar ? Gap + Bar : 0) });
            setH.Invoke(grid, new object[] { v.DispH * G + (hBar ? Gap + Bar : 0) });
        }

        // ---------------- 每帧 ----------------
        public static void Tick()
        {
            if (views.Count == 0) return;
            // 滚轮只作用于鼠标下最上层的那个格子（窗口叠在一起时不会一起滚）
            hoveredGrid = Input.mouseScrollDelta.y != 0 ? TopGrid(Input.mousePosition) : null;
            List<GameGridInventory> dead = null;
            foreach (var v in views.Values)
            {
                GameGridInventory g = v.Grid;
                RectTransform h = null;
                try { h = g.handler?.rectTransform; } catch { }
                if (h == null) { (dead ?? (dead = new List<GameGridInventory>())).Add(g); continue; }
                try { Maintain(v, h); }
                catch (Exception e) { Log.Error(Loc.T("滚动容器"), e); (dead ?? (dead = new List<GameGridInventory>())).Add(g); }
            }
            if (dead != null) foreach (var g in dead) Remove(g);
        }

        static void Maintain(View v, RectTransform h)
        {
            int g = G;
            int realW = v.Grid.inventoryShape.width, realH = v.Grid.inventoryShape.height;
            int maxX = Math.Max(0, realW - v.DispW), maxY = Math.Max(0, realH - v.DispH);

            // 视口：游戏重新挂载格子（例如重新打开窗口）后，把视口跟过去
            if (v.Viewport == null) v.Viewport = MakeViewport(v, h);
            if (h.parent != v.Viewport) Mount(v, h);
            if (!v.Viewport.gameObject.activeInHierarchy) return;
            v.Viewport.sizeDelta = v.Bars.sizeDelta = new Vector2(v.DispW * g, v.DispH * g);

            // 输入
            Camera cam = CamOf(v.Viewport);
            Vector2 mouse = Input.mousePosition;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0 && (hoveredGrid == v.Grid || Over(v.VTrack, mouse, cam, 0) || Over(v.HTrack, mouse, cam, 0)))
            {
                int step = -Math.Sign(wheel);
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || maxY == 0) v.ScrollX += step;
                else v.ScrollY += step;
            }
            if (Input.GetMouseButtonDown(0))
            {
                if (maxY > 0 && Over(v.VTrack, mouse, cam, 2)) v.DragAxis = 0;
                else if (maxX > 0 && Over(v.HTrack, mouse, cam, 2)) v.DragAxis = 1;
            }
            if (!Input.GetMouseButton(0)) v.DragAxis = -1;
            if (v.DragAxis == 0) v.ScrollY = Mathf.RoundToInt(Fraction(v.VTrack, mouse, cam, false) * maxY);
            if (v.DragAxis == 1) v.ScrollX = Mathf.RoundToInt(Fraction(v.HTrack, mouse, cam, true) * maxX);
            v.ScrollX = Mathf.Clamp(v.ScrollX, 0, maxX);
            v.ScrollY = Mathf.Clamp(v.ScrollY, 0, maxY);

            // 平移内容
            h.anchoredPosition = new Vector2(-v.ScrollX * g, v.ScrollY * g);

            // 滚动条
            float vw = v.DispW * g, vh = v.DispH * g;
            Place(v.VTrack, maxY > 0, new Vector2(vw + Gap, 0), new Vector2(Bar, vh));
            Place(v.HTrack, maxX > 0, new Vector2(0, -(vh + Gap)), new Vector2(vw, Bar));
            if (maxY > 0)
            {
                float len = Mathf.Max(Bar, vh * v.DispH / realH);
                Place(v.VThumb, true, new Vector2(0, -(vh - len) * v.ScrollY / maxY), new Vector2(Bar, len));
            }
            if (maxX > 0)
            {
                float len = Mathf.Max(Bar, vw * v.DispW / realW);
                Place(v.HThumb, true, new Vector2((vw - len) * v.ScrollX / maxX, 0), new Vector2(len, Bar));
            }
        }

        // ---------------- 构建 ----------------
        static RectTransform MakeViewport(View v, RectTransform h)
        {
            var go = new GameObject("AdminScrollViewport", typeof(RectTransform));
            var vp = (RectTransform)go.transform;
            vp.SetParent(h.parent, false);
            vp.SetSiblingIndex(h.GetSiblingIndex());
            vp.anchorMin = h.anchorMin; vp.anchorMax = h.anchorMax; vp.pivot = h.pivot;
            vp.anchoredPosition = h.anchoredPosition;
            go.AddComponent<RectMask2D>();
            // 滚动条不能放在视口里（会被遮罩裁掉），放在与视口同级、同位置同大小的节点下
            var bars = new GameObject("AdminScrollBars", typeof(RectTransform));
            v.Bars = (RectTransform)bars.transform;
            v.VTrack = Rect(v.Bars, "AdminScrollV", new Color(0f, 0f, 0f, 0.55f), true);
            v.VThumb = Rect(v.VTrack, "thumb", new Color(0.85f, 0.78f, 0.6f, 0.95f), false);
            v.HTrack = Rect(v.Bars, "AdminScrollH", new Color(0f, 0f, 0f, 0.55f), true);
            v.HThumb = Rect(v.HTrack, "thumb", new Color(0.85f, 0.78f, 0.6f, 0.95f), false);
            return vp;
        }

        /// <summary>把视口和滚动条节点放到格子当前所在的位置。</summary>
        static void Mount(View v, RectTransform h)
        {
            Transform p = h.parent;
            int idx = h.GetSiblingIndex();
            foreach (RectTransform rt in new[] { v.Viewport, v.Bars })
            {
                rt.SetParent(p, false);
                rt.anchorMin = h.anchorMin; rt.anchorMax = h.anchorMax; rt.pivot = h.pivot;
                rt.anchoredPosition = h.anchoredPosition;
            }
            v.Viewport.SetSiblingIndex(idx);
            v.Bars.SetSiblingIndex(idx + 1);
            h.SetParent(v.Viewport, false);
        }

        static RectTransform Rect(Transform parent, string name, Color c, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            var img = go.AddComponent<Image>();
            img.color = c; img.raycastTarget = raycast;
            go.SetActive(false);
            return rt;
        }

        static void Place(RectTransform rt, bool show, Vector2 pos, Vector2 size)
        {
            if (rt == null) return;
            if (rt.gameObject.activeSelf != show) rt.gameObject.SetActive(show);
            if (!show) return;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        static GameGridInventory hoveredGrid;
        static readonly List<UnityEngine.EventSystems.RaycastResult> hits = new List<UnityEngine.EventSystems.RaycastResult>();

        static GameGridInventory TopGrid(Vector2 mouse)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return null;
            hits.Clear();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = mouse }, hits);
            foreach (var r in hits)
            {
                TreeNodeRender n = r.gameObject.GetComponent<TreeNodeRender>();
                if ((object)n == null) continue;
                PixelElement e = n.FindParentElement();
                if (e is GameGridInventory g) return g;
                if (e is GameItem it) return it.parentInventory as GameGridInventory;
                return null;
            }
            return null;
        }

        static Camera CamOf(RectTransform rt)
        {
            Canvas c = rt.GetComponentInParent<Canvas>();
            if (c == null) return null;
            c = c.rootCanvas;
            return c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
        }

        static bool Over(RectTransform rt, Vector2 mouse, Camera cam, float extra)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, mouse, cam, out Vector2 local)) return false;
            Rect r = rt.rect;
            r.xMax += extra; r.yMin -= extra;
            return r.Contains(local);
        }

        static float Fraction(RectTransform track, Vector2 mouse, Camera cam, bool horizontal)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, mouse, cam, out Vector2 local)) return 0;
            Rect r = track.rect;
            return horizontal ? Mathf.InverseLerp(r.xMin, r.xMax, local.x) : Mathf.InverseLerp(r.yMax, r.yMin, local.y);
        }
    }

    [HarmonyPatch(typeof(GameGridInventory), "ValidateBackground")]
    static class Patch_GridValidateBackground
    {
        static void Prefix(GameGridInventory __instance) { try { ScrollGrid.BeforeBackground(__instance); } catch { } }
        static void Postfix(GameGridInventory __instance) { try { ScrollGrid.AfterBackground(__instance); } catch { } }
    }
}
