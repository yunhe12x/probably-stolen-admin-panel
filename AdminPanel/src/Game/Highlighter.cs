using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AdminPanel
{
    /// <summary>
    /// 在游戏原生的物品格子上直接画彩色方框（不需要打开面板）：
    /// 顾客想买的物品、会被顾客识破的物品、柜台上的问题货，以及鼠标悬停物品的所有关联物品。
    /// 方框是挂在物品 UI 节点（GameItemElement.middle）下的子物体，随物品移动/隐藏/销毁。
    /// </summary>
    public static class Highlighter
    {
        public static readonly Flag WantHL = new Flag("hl_want", Loc.T("角标：当前顾客想买的物品"), Loc.T("在你的背包/储物箱里，用绿色角标圈出当前顾客会买的物品；黄色 = 他想要但买不起（超预算）或同类已买过；橙色 = 他想要，但他会当场识破这件物品的隐藏缺陷（−1 声望、按真实价格成交）。"), true);
        public static readonly Flag RelatedHL = new Flag("hl_related", Loc.T("角标：悬停物品的关联物品"), Loc.T("鼠标停在任一物品上时，呼吸闪烁圈出与它相关的物品：青色 = 能用在它身上的工具/钥匙卡/维修材料，或它能作用的物品；紫色 = 配方/投料关系（它的原料、能加工它的机器、能把它放进去的机器，如废料→熔炉）；白色 = 同种物品。"), true);
        public static readonly Flag DangerHL = new Flag("hl_danger", Loc.T("问题标记：柜台上的物品"), Loc.T("在柜台上的物品（顾客的货和你放上去的货）左上角显示问题标记：每种问题一个彩色小方块，写一个字（赝/赃/禁/瑕/假/毒/标/惊/奖）。"), true);
        public static readonly Flag DangerOwnedHL = new Flag("hl_issue_owned", Loc.T("问题标记：我自己的物品"), Loc.T("在你背包、储物箱、展示柜里的物品上也显示问题标记（只画在当前打开的窗口里）。"), true);

        public static readonly Color Want = new Color(0.42f, 0.9f, 0.55f);
        public static readonly Color WantBlocked = new Color(0.95f, 0.82f, 0.4f);
        public static readonly Color Scam = new Color(0.98f, 0.6f, 0.3f);
        public static readonly Color RelTool = new Color(0.4f, 0.85f, 0.95f);
        public static readonly Color RelRecipe = new Color(0.75f, 0.58f, 0.98f);
        public static readonly Color RelSame = new Color(0.88f, 0.88f, 0.9f);

        class Frame { public GameObject Root; public Image[] Edges; public Color Color; public Vector2 Size; }
        class Badges { public GameObject Root; public List<Image> Bg = new List<Image>(); public List<Text> Txt = new List<Text>(); public string Sig; }

        static readonly Dictionary<GameItemElement, Frame> frames = new Dictionary<GameItemElement, Frame>();
        static readonly Dictionary<GameItemElement, Badges> badges = new Dictionary<GameItemElement, Badges>();
        static Dictionary<GameItemElement, Color> baseMarks = new Dictionary<GameItemElement, Color>();
        static Dictionary<GameItemElement, Color> relMarks = new Dictionary<GameItemElement, Color>();
        static Dictionary<GameItemElement, List<IssueKind>> issueMarks = new Dictionary<GameItemElement, List<IssueKind>>();
        static float nextBase, nextRel;
        static GameItem hovered;
        static Font font;
        static readonly Dictionary<GameItemElement, float> flashes = new Dictionary<GameItemElement, float>();
        public static readonly Color FlashColor = new Color(1f, 1f, 0.85f);

        /// <summary>让物品闪烁几秒（局势小窗/交易助手的「定位」按钮用），开关关闭时也有效。</summary>
        public static void Flash(GameItem it, float seconds = 4f)
        {
            if (it is GameItemElement el) flashes[el] = Time.realtimeSinceStartup + seconds;
        }

        /// <summary>悬停物品的关联统计（给 HUD 显示）。</summary>
        public static string HoverSummary { get; private set; }
        public static int WantCount, WantBlockedCount, ScamCount, DangerCount;

        public static bool AnyOn => WantHL || RelatedHL || DangerHL || DangerOwnedHL;

        public static void Tick()
        {
            if (!Game.InRun || (!AnyOn && flashes.Count == 0)) { ClearAll(); return; }
            float now = Time.realtimeSinceStartup;
            if (now >= nextBase) { nextBase = now + 0.5f; Safe.Run(Loc.T("高亮计算"), ComputeBase); }
            Safe.Run(Loc.T("悬停关联"), () => UpdateHover(now));
            Apply(now);
            ApplyBadges();
        }

        // ---------------- 基础标记：顾客想要 / 识破风险；问题标记 ----------------
        static void ComputeBase()
        {
            var m = new Dictionary<GameItemElement, Color>();
            WantCount = WantBlockedCount = ScamCount = DangerCount = 0;
            StoreClient c = Game.CurrentClient;
            if (WantHL && c != null && Safe.Get(() => c.IsClientBuying()))
            {
                foreach (var s in Trade.WhatClientBuys(c))
                {
                    if (!(s.Item is GameItemElement el)) continue;
                    Color col;
                    if (Safe.Get(() => Trade.WillExposeDefect(c, s.Item))) { col = Scam; ScamCount++; }
                    else if (s.Affordable && s.Reason == null) { col = Want; WantCount++; }
                    else { col = WantBlocked; WantBlockedCount++; }
                    m[el] = col;
                }
            }
            baseMarks = m;

            // 问题标记：只给当前看得见的物品算（关着的箱子里的不算，省性能）
            var im = new Dictionary<GameItemElement, List<IssueKind>>();
            void Mark(GameItem it)
            {
                if (!(it is GameItemElement el) || im.ContainsKey(el) || el.middle == null || !el.middle.gameObject.activeInHierarchy) return;
                var ks = Issues.Kinds(Issues.Of(it)).Where(k => Issues.Def(k).Show).ToList();
                if (ks.Count > 0) im[el] = ks;
            }
            var counter = Game.CounterItems(true).Concat(Game.CounterItems(false)).ToList();
            foreach (var it in counter)
                if (!Safe.Get(() => GeneralHelper.IsItemOwned(it)) && Issues.AnyBad(it)) DangerCount++;
            if (DangerHL) foreach (var it in counter) Mark(it);
            if (DangerOwnedHL) foreach (var it in Game.OwnedItems().Concat(Game.UnownedInStorage())) Mark(it);
            issueMarks = im;
        }

        /// <summary>赝品 / 赃物 / 违禁 / 隐藏缺陷 / 造假 / 有毒 / 错标（统一来自 Issues）。</summary>
        public static bool IsDanger(GameItem it) => Issues.AnyBad(it);

        // ---------------- 悬停关联 ----------------
        static void UpdateHover(float now)
        {
            GameItem h = null;
            if (RelatedHL && !UIDragHandler.isDraggingAnyUI && !(ItemMouseDragHandler.current != null && ItemMouseDragHandler.current.IsDraggingItem))
            {
                h = RenderHandler.RaycastElement<GameItem>(Input.mousePosition);
                if (h != null && h.isDebugMenu) h = null;
            }
            if (h == null) { hovered = null; relMarks.Clear(); HoverSummary = null; return; }
            if (h == hovered && now < nextRel) return;
            hovered = h; nextRel = now + 1f;
            relMarks = ComputeRelated(h, out string summary);
            HoverSummary = summary;
        }

        static Dictionary<GameItemElement, Color> ComputeRelated(GameItem h, out string summary)
        {
            var m = new Dictionary<GameItemElement, Color>();
            var owned = Game.OwnedItems().Where(i => i != null && i != h).ToList();
            int nTool = 0, nRecipe = 0, nSame = 0;
            void Mark(GameItem it, Color c, ref int n)
            {
                if (it is GameItemElement el && !m.ContainsKey(el)) { m[el] = c; n++; }
            }

            // 1) 工具关系：能作用于它的 / 它能作用的 / 它的需求清单
            var toolIds = new HashSet<string>();
            foreach (var u in Requirements.UsableOn(h, false)) if (u.Have) toolIds.Add(u.Id);
            foreach (var r in Requirements.Analyze(h)) foreach (var n in r.Needs) toolIds.Add(n);
            foreach (var it in owned) if (toolIds.Contains(it.identifier)) Mark(it, RelTool, ref nTool);
            if (h.canThisTargetItemFunc != null) foreach (var t in Requirements.TargetsOf(h)) Mark(t, RelTool, ref nTool);

            // 2) 配方/投料关系：它是机器 → 它的原料、工具、投料口收的东西；它是原料 → 能加工它、能放进它的机器
            //    熔炉、焚化炉、水培机这类机器不走配方，而是靠内部格子的过滤规则决定收什么，所以两种都要看。
            var myRecipes = Safe.Get(() => h.recipeManager?.availableRecipes);
            var myInputs = InputSlots(h);
            foreach (var it in owned)
            {
                if (it is GameItemElement e0 && m.ContainsKey(e0)) continue;
                bool rel = false;
                if (myRecipes != null)
                    foreach (var r in myRecipes)
                        if (Accepts(r, it)) { rel = true; break; }
                if (!rel) foreach (var inv in myInputs) if (Takes(inv, it)) { rel = true; break; }
                if (!rel)
                {
                    var theirs = Safe.Get(() => it.recipeManager?.availableRecipes);
                    if (theirs != null) foreach (var r in theirs) if (Accepts(r, h)) { rel = true; break; }
                }
                if (!rel) foreach (var inv in InputSlots(it)) if (Takes(inv, h)) { rel = true; break; }
                if (rel) Mark(it, RelRecipe, ref nRecipe);
            }

            // 3) 同种物品
            foreach (var it in owned) if (it.identifier == h.identifier) Mark(it, RelSame, ref nSame);

            var parts = new List<string>();
            if (nTool > 0) parts.Add(Ui.Col(Loc.T("工具/目标 ") + nTool, RelTool));
            if (nRecipe > 0) parts.Add(Ui.Col(Loc.T("配方/投料 ") + nRecipe, RelRecipe));
            if (nSame > 0) parts.Add(Ui.Col(Loc.T("同种 ") + nSame, RelSame));
            summary = h.name + Loc.T("：") + (parts.Count > 0 ? string.Join("  ", parts) : Ui.Col(Loc.T("你没有与它相关的物品"), Ui.Dim));
            return m;
        }

        static bool Accepts(CraftingRecipe r, GameItem it)
        {
            if (r == null) return false;
            if (r.requiredMaterials != null) foreach (var f in r.requiredMaterials) if (f != null && Safe.Get(() => f.Filter(it))) return true;
            if (r.requiredTools != null) foreach (var f in r.requiredTools) if (f != null && Safe.Get(() => f.Filter(it))) return true;
            return false;
        }

        // ---------------- 投料口 ----------------
        // 物品自己的内部格子里，带过滤规则（mayInventoryAddItemFunc）、而且挑东西的那些，算作"投料口"。
        // 普通箱子要么没有规则，要么几乎什么都收，不算关联，否则悬停任何东西都会把所有箱子圈出来。
        class InputCache { public float Time; public List<GameInventory> Slots; }
        static readonly Dictionary<GameItem, InputCache> inputCache = new Dictionary<GameItem, InputCache>();
        static readonly Dictionary<GameInventory, KeyValuePair<float, bool>> pickyCache = new Dictionary<GameInventory, KeyValuePair<float, bool>>();

        static List<GameInventory> InputSlots(GameItem item)
        {
            float now = Time.realtimeSinceStartup;
            if (item == null || item.contentWindow == null) return new List<GameInventory>();
            if (inputCache.TryGetValue(item, out var c) && now - c.Time < 10f) return c.Slots;
            var slots = Safe.Get(() => GraphUtils.FindAllChildrenType<GameInventory>(item)
                .Where(inv => inv != null && inv.mayInventoryAddItemFunc != null && inv.GetParentItem() == item && IsPicky(inv, now)).ToList(), new List<GameInventory>());
            if (inputCache.Count > 2000) inputCache.Clear();
            inputCache[item] = new InputCache { Time = now, Slots = slots };
            return slots;
        }

        /// <summary>用你所有物品的种类试一遍：收下的种类不到一半才算"挑食"的投料口。</summary>
        static bool IsPicky(GameInventory inv, float now)
        {
            if (pickyCache.TryGetValue(inv, out var p) && now - p.Key < 30f) return p.Value;
            var kinds = Game.OwnedItems().Where(i => i != null).GroupBy(i => i.identifier).Select(g => g.First()).ToList();
            int yes = kinds.Count(i => Takes(inv, i));
            bool picky = yes > 0 ? yes * 2 < kinds.Count : kinds.Count > 0;
            if (pickyCache.Count > 2000) pickyCache.Clear();
            pickyCache[inv] = new KeyValuePair<float, bool>(now, picky);
            return picky;
        }

        static bool Takes(GameInventory inv, GameItem it)
        {
            if (inv == null || it == null || GraphUtils.FindParentEquals(inv, it)) return false;
            var f = inv.mayInventoryAddItemFunc;
            return f != null && Safe.Get(() => f.InvokeAllReduce(it, inv, InvokeFuncExtensions.BoolReduceOR));
        }

        // ---------------- 绘制 ----------------
        // 样式：四个细角标（无填充），不遮挡物品图标；悬停关联的角标缓慢呼吸。
        // 尺寸按物品"旋转后"的占格（globalWidth/globalHeight）计算并锚定在左上角，
        // 与游戏绘制钉选标记的方式一致，所以旋转、翻转后都能贴合。
        static void Apply(float now)
        {
            float breathe = 0.55f + 0.4f * Mathf.Sin(now * 3.2f);
            var want = new Dictionary<GameItemElement, KeyValuePair<Color, bool>>();
            foreach (var kv in baseMarks) want[kv.Key] = new KeyValuePair<Color, bool>(kv.Value, false);
            foreach (var kv in relMarks) want[kv.Key] = new KeyValuePair<Color, bool>(kv.Value, true);
            // 「定位」的物品：亮白色快速闪烁几秒，优先级最高
            foreach (var kv in flashes.ToList())
            {
                if (now > kv.Value || kv.Key == null || kv.Key.IsDestroyed()) { flashes.Remove(kv.Key); continue; }
                want[kv.Key] = new KeyValuePair<Color, bool>(FlashColor, true);
            }

            var dead = new List<GameItemElement>();
            foreach (var kv in frames)
            {
                if (kv.Value.Root == null || kv.Key.IsDestroyed()) { dead.Add(kv.Key); continue; }
                if (!want.ContainsKey(kv.Key) && kv.Value.Root.activeSelf) kv.Value.Root.SetActive(false);
            }
            foreach (var d in dead) { if (frames[d].Root != null) UnityEngine.Object.Destroy(frames[d].Root); frames.Remove(d); }

            int g = UISettings.current.gridSize;
            foreach (var kv in want)
            {
                GameItemElement el = kv.Key;
                if (el == null || el.IsDestroyed() || el.middle == null) continue;
                if (!frames.TryGetValue(el, out Frame f) || f.Root == null) { f = Make(el); if (f == null) continue; frames[el] = f; }
                if (!f.Root.activeSelf) { f.Root.SetActive(true); f.Root.transform.SetAsLastSibling(); }
                GridShape s = el.modifiedShape;
                if (s != null) Resize(f, new Vector2(s.globalWidth * g, s.globalHeight * g), g);
                Color c = kv.Value.Key;
                SetColor(f, new Color(c.r, c.g, c.b, kv.Value.Value ? breathe : 0.95f));
            }
        }

        static void SetColor(Frame f, Color c)
        {
            if (f.Color == c) return;
            f.Color = c;
            foreach (var e in f.Edges) e.color = c;
        }

        static void Resize(Frame f, Vector2 size, int g)
        {
            if (f.Size == size) return;
            f.Size = size;
            ((RectTransform)f.Root.transform).sizeDelta = size;
            float t = Mathf.Max(1.5f, g * 0.1f);                                  // 线宽
            float len = Mathf.Clamp(Mathf.Min(size.x, size.y) * 0.3f, t * 2.5f, g * 0.75f); // 角标臂长
            for (int i = 0; i < 4; i++)
            {
                ((RectTransform)f.Edges[i * 2].transform).sizeDelta = new Vector2(len, t);     // 横
                ((RectTransform)f.Edges[i * 2 + 1].transform).sizeDelta = new Vector2(t, len); // 竖
            }
        }

        static readonly Vector2[] Corners = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };

        static Frame Make(GameItemElement el)
        {
            try
            {
                var go = new GameObject("AdminHighlight", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(el.middle.rectTransform, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = Vector2.zero;
                var f = new Frame { Root = go, Color = Color.clear, Size = new Vector2(-1, -1), Edges = new Image[8] };
                for (int i = 0; i < 4; i++)
                {
                    f.Edges[i * 2] = Part(rt, Corners[i]);
                    f.Edges[i * 2 + 1] = Part(rt, Corners[i]);
                }
                rt.SetAsLastSibling();
                return f;
            }
            catch (Exception e) { Log.Error(Loc.T("创建高亮框"), e); return null; }
        }

        static Image Part(RectTransform parent, Vector2 corner)
        {
            var go = new GameObject("c", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = corner; rt.pivot = corner; rt.anchoredPosition = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }
        // ---------------- 问题标记（左上角小方块，每种问题一个字）----------------
        static void ApplyBadges()
        {
            var dead = new List<GameItemElement>();
            foreach (var kv in badges)
            {
                if (kv.Value.Root == null || kv.Key.IsDestroyed()) { dead.Add(kv.Key); continue; }
                if (!issueMarks.ContainsKey(kv.Key) && kv.Value.Root.activeSelf) kv.Value.Root.SetActive(false);
            }
            foreach (var d in dead) { if (badges[d].Root != null) UnityEngine.Object.Destroy(badges[d].Root); badges.Remove(d); }

            int g = UISettings.current.gridSize;
            float s = Mathf.Max(7f, g * 0.6f), gap = Mathf.Max(1f, g * 0.06f);
            foreach (var kv in issueMarks)
            {
                GameItemElement el = kv.Key;
                if (el == null || el.IsDestroyed() || el.middle == null) continue;
                if (!badges.TryGetValue(el, out Badges b) || b.Root == null) { b = MakeBadges(el); if (b == null) continue; badges[el] = b; }
                if (!b.Root.activeSelf) b.Root.SetActive(true);
                b.Root.transform.SetAsLastSibling();
                // 一行放得下几个就画几个（按严重程度排序，最严重的在最左边）
                GridShape shape = el.modifiedShape;
                int fit = Mathf.Max(1, Mathf.FloorToInt(((shape?.globalWidth ?? 1) * g + gap) / (s + gap)));
                var ks = kv.Value.Take(fit).ToList();
                string sig = string.Join(",", ks) + "|" + s;
                if (b.Sig == sig) continue;
                b.Sig = sig;
                while (b.Bg.Count < ks.Count) AddBadge(b);
                for (int i = 0; i < b.Bg.Count; i++)
                {
                    bool on = i < ks.Count;
                    b.Bg[i].gameObject.SetActive(on);
                    if (!on) continue;
                    var d = Issues.Def(ks[i]);
                    var rt = b.Bg[i].rectTransform;
                    rt.sizeDelta = new Vector2(s, s);
                    rt.anchoredPosition = new Vector2(i * (s + gap) + gap, -gap);
                    b.Bg[i].color = new Color(d.Color.r * 0.55f, d.Color.g * 0.55f, d.Color.b * 0.55f, 0.92f);
                    b.Txt[i].text = d.Mark;
                    b.Txt[i].color = Color.Lerp(d.Color, Color.white, 0.55f);
                    b.Txt[i].fontSize = Mathf.Max(6, Mathf.RoundToInt(s * 0.82f));
                }
            }
        }

        static Badges MakeBadges(GameItemElement el)
        {
            try
            {
                var go = new GameObject("AdminIssues", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(el.middle.rectTransform, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = Vector2.zero; rt.sizeDelta = Vector2.zero;
                return new Badges { Root = go };
            }
            catch (Exception e) { Log.Error(Loc.T("创建问题标记"), e); return null; }
        }

        static void AddBadge(Badges b)
        {
            if (font == null) font = Safe.Get(() => Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Arial" }, 16));
            var bg = new GameObject("b", typeof(RectTransform)).AddComponent<Image>();
            bg.rectTransform.SetParent(b.Root.transform, false);
            bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0, 1); bg.rectTransform.pivot = new Vector2(0, 1);
            bg.raycastTarget = false;
            var t = new GameObject("t", typeof(RectTransform)).AddComponent<Text>();
            t.rectTransform.SetParent(bg.rectTransform, false);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one; t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            t.font = font; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.fontStyle = FontStyle.Bold;
            b.Bg.Add(bg); b.Txt.Add(t);
        }

        public static void ClearAll()
        {
            inputCache.Clear(); pickyCache.Clear();
            if (frames.Count == 0 && badges.Count == 0 && baseMarks.Count == 0 && relMarks.Count == 0) return;
            foreach (var f in frames.Values) if (f.Root != null) UnityEngine.Object.Destroy(f.Root);
            foreach (var b in badges.Values) if (b.Root != null) UnityEngine.Object.Destroy(b.Root);
            frames.Clear(); badges.Clear(); baseMarks.Clear(); relMarks.Clear(); issueMarks.Clear(); hovered = null; HoverSummary = null;
        }
    }
}
