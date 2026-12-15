using System;
using UnityEngine;
using UnityEngine.UI;

namespace AdminPanel
{
    public class AdminMod : IMod
    {
        public const string ID = "admin_panel";
        public static ModManifest Manifest;
        static GameObject host;

        public void Init(ModManifest manifest)
        {
            Manifest = manifest;
            Cheats.LoadPersisted();
            DifficultyOverrides.Load();
        }

        static void AppendTooltip(RichTextBuilder b, GameItem item)
        {
            if (AdminHost.Quitting) return;
            if (Cheats.TruthTooltip) Safe.Run("tooltip", () => ItemTruth.AppendToTooltip(b, item));
            if (Cheats.ReqTooltip) Safe.Run("tooltip-req", () => Requirements.AppendToTooltip(b, item));
        }

        public void OnEnable()
        {
            if (host != null || AdminHost.Quitting) return;
            host = new GameObject("AdminPanelHost");
            UnityEngine.Object.DontDestroyOnLoad(host);
            host.AddComponent<AdminHost>();
            ModHook.OnCreateTooltipLate += AppendTooltip;
            ModHook.OnNewGameStarted += Cheats.OnNewGameStarted;
            ModHook.OnGameLoadedLate += Cheats.OnGameLoaded;
            ModHook.OnGameLoadedInit += DifficultyOverrides.Reset;
            ModHelper.AddDebugFunction(ID, ModHelper.DEBUG_CATEGORY_MODDING, Loc.T("打开管理员面板 (Admin Panel)"), () => AdminHost.Visible = true, false);
            Log.Add(Loc.T("管理员面板已加载。按 ") + AdminHost.ToggleKey + Loc.T(" 打开/关闭。"));
        }

        public void OnDisable()
        {
            ModHook.OnCreateTooltipLate -= AppendTooltip;
            ModHook.OnNewGameStarted -= Cheats.OnNewGameStarted;
            ModHook.OnGameLoadedLate -= Cheats.OnGameLoaded;
            ModHook.OnGameLoadedInit -= DifficultyOverrides.Reset;
            ModHelper.RemoveDebugFunctions(ID);
            DifficultyOverrides.Reset();
            if (host != null && !AdminHost.Quitting)
            {
                host.SetActive(false);
                UnityEngine.Object.Destroy(host);
            }
            host = null;
        }
    }

    public class AdminHost : MonoBehaviour
    {
        public static bool Visible;
        public static KeyCode ToggleKey = (KeyCode)Settings.GetInt("toggle_key", (int)KeyCode.F7);
        public static float Scale = Settings.GetFloat("ui_scale", 0f);
        public static int FontSize = Settings.GetInt("font_size", 14);
        public static AdminHost Instance;
        /// <summary>游戏请求退出后停止逐帧逻辑和锁定写回。</summary>
        public static bool Quitting;

        Rect win;
        Vector2 sideScroll, contentScroll;
        int tab = Settings.GetInt("tab", 0);
        bool resizing; Vector2 resizeStart; Rect resizeStartRect;
        RectTransform blocker, hudBlocker; Canvas canvas;
        Rect hudRect; Vector2 hudSavedPos;

        static readonly string[] TabNames =
        {
            Loc.T("总览"), Loc.T("上帝视角"), Loc.T("交易助手"), Loc.T("物资"), Loc.T("物品关系"), Loc.T("需求与用途"), Loc.T("客人"), Loc.T("事件"), Loc.T("势力声望"),
            Loc.T("经济店铺"), Loc.T("安保"), Loc.T("健康"), Loc.T("难度规则"), Loc.T("升级与特性"), Loc.T("局外/开局"), Loc.T("容器尺寸"), Loc.T("作弊开关"), Loc.T("高级字段"), Loc.T("日志与设置")
        };
        static readonly string[] TabHints =
        {
            Loc.T("当前局面速览 + 常用一键操作"),
            Loc.T("后面的顾客是谁、预算多少、是否通缉/改造人；柜台物品真伪；未来事件；彩票"),
            Loc.T("当前顾客会买你哪些东西、出价范围、讲价/勒索成功率"),
            Loc.T("按名称/类别搜索全部物品并生成到背包或柜台；预制真/假物品"),
            Loc.T("物品被哪些配方使用、需要什么工具识破、哪些顾客会买"),
            Loc.T("开锁需要哪张卡、维修/拆解需要什么、机器缺电、哪些工具能用在某物品上（反之亦然）"),
            Loc.T("全部顾客类型：插队、排到最后、分析偏好；编辑当前顾客"),
            Loc.T("全部空间站事件：立即触发、N 天后触发、修改剩余天数/结束；夜间事件"),
            Loc.T("各势力声望滑条、势力特性解锁阈值"),
            Loc.T("资金、人情点、房租、贷款、加价、吸引力、按揭等"),
            Loc.T("证据等级、罪行记录、检查倒计时、通缉、警报"),
            Loc.T("伤势、成瘾、幸运值"),
            Loc.T("当前难度的全部规则参数（含四档原版值），可保存为自定义覆盖"),
            Loc.T("地下网络升级（解锁/锁回）、开局特性（添加/移除）、势力特性"),
            Loc.T("开局能力点、特性槽、首局解锁、开局赠送资金/物品"),
            Loc.T("主背包与各类容器的格子尺寸"),
            Loc.T("资金保护、零证据、无限预算、必定讲价成功、刮刮乐头奖、彩票操纵……"),
            Loc.T("PlayerStore / StoreStation / SecData / HealthData / 客流 / 当前顾客 的所有原始字段（可锁定）"),
            Loc.T("操作日志、锁定列表、热键、界面缩放与字号")
        };

        void Awake()
        {
            Instance = this;
            Application.quitting += OnQuitting;
            float w = Settings.GetFloat("win_w", 1180), h = Settings.GetFloat("win_h", 760);
            win = new Rect(Settings.GetFloat("win_x", 60), Settings.GetFloat("win_y", 40), w, h);
            CreateBlocker();
        }

        void CreateBlocker()
        {
            GameObject go = new GameObject("AdminPanelBlocker");
            go.transform.SetParent(transform, false);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            go.AddComponent<GraphicRaycaster>();
            GameObject img = new GameObject("Block");
            img.transform.SetParent(go.transform, false);
            Image i = img.AddComponent<Image>();
            i.color = new Color(0, 0, 0, 0.001f);
            i.raycastTarget = true;
            blocker = i.rectTransform;
            blocker.anchorMin = blocker.anchorMax = Vector2.zero;
            blocker.pivot = Vector2.zero;
            GameObject img2 = new GameObject("HudBlock");
            img2.transform.SetParent(go.transform, false);
            Image i2 = img2.AddComponent<Image>();
            i2.color = new Color(0, 0, 0, 0.001f);
            i2.raycastTarget = true;
            hudBlocker = i2.rectTransform;
            hudBlocker.anchorMin = hudBlocker.anchorMax = Vector2.zero;
            hudBlocker.pivot = Vector2.zero;
            go.SetActive(false);
        }

        void OnQuitting()
        {
            if (Quitting) return;
            Quitting = true;
            Visible = false;
            try { Settings.Save(); } catch { }
            enabled = false;
            UnityEngine.Object.Destroy(gameObject);
        }

        void OnDestroy()
        {
            Application.quitting -= OnQuitting;
            if (Instance != this) return;
            Instance = null;
            Visible = false;
            ItemCatalog.Reset();
            Locks.Clear();
        }

        float EffectiveScale => Scale > 0.1f ? Scale : Mathf.Clamp(Screen.height / 1080f, 0.75f, 2f);

        void Update()
        {
            if (Quitting) return;
            Game.TrackRun();
            if (Input.GetKeyDown(ToggleKey)) { Visible = !Visible; if (!Visible) SaveWin(); }
            StatusHud.Tick();
            bool hud = StatusHud.ShouldShow && hudRect.width > 0;
            if (canvas != null)
            {
                canvas.gameObject.SetActive(Visible || hud);
                float s = EffectiveScale;
                blocker.gameObject.SetActive(Visible);
                if (Visible)
                {
                    blocker.anchoredPosition = new Vector2(win.x * s, Screen.height - (win.y + win.height) * s);
                    blocker.sizeDelta = new Vector2(win.width * s, win.height * s);
                }
                hudBlocker.gameObject.SetActive(hud);
                if (hud)
                {
                    hudBlocker.anchoredPosition = new Vector2(hudRect.x * s, Screen.height - (hudRect.y + hudRect.height) * s);
                    hudBlocker.sizeDelta = new Vector2(hudRect.width * s, hudRect.height * s);
                }
            }
            if (!Input.GetMouseButton(0) && hudRect.position != hudSavedPos && hudRect.width > 0) { hudSavedPos = hudRect.position; StatusHud.SavePos(); }
        }

        void LateUpdate()
        {
            if (Quitting) return;
            ItemCatalog.Tick();
            Locks.Apply();
            Cheats.Tick();
            Highlighter.Tick();
            ScrollGrid.Tick();
            Recall.Tick();
        }

        void SaveWin()
        {
            Settings.SetFloat("win_x", win.x); Settings.SetFloat("win_y", win.y); Settings.SetFloat("win_w", win.width); Settings.SetFloat("win_h", win.height);
            Settings.SetInt("tab", tab); Settings.Save();
        }

        void OnGUI()
        {
            if (Quitting) return;
            bool hud = StatusHud.ShouldShow;
            if (!hud) hudRect = default;
            if (!Visible && !hud) return;
            Ui.Init(FontSize);
            GUISkin oldSkin = GUI.skin;
            GUI.skin = Skin.Get(Ui.Font, FontSize); // 窗口会记住创建时的皮肤，结尾换回不影响它们
            float s = EffectiveScale;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1));
            GUI.depth = -1000;
            float maxW = Screen.width / s, maxH = Screen.height / s;
            if (hud)
            {
                hudRect = StatusHud.Draw();
                StatusHud.Rect.x = Mathf.Clamp(StatusHud.Rect.x, -StatusHud.Rect.width + 80, maxW - 80);
                StatusHud.Rect.y = Mathf.Clamp(StatusHud.Rect.y, 0, maxH - 24);
            }
            if (Visible)
            {
                win = GUI.Window(0x41444d, win, DrawWindow, GUIContent.none, Ui.Window);
                win.x = Mathf.Clamp(win.x, -win.width + 120, maxW - 120);
                win.y = Mathf.Clamp(win.y, 0, maxH - 40);
            }
            GUI.matrix = old;
            GUI.skin = oldSkin;
        }

        void DrawWindow(int id)
        {
            // 窗口回调在 OnGUI 之后才执行，悬停说明的帧管理必须放在这里
            Ui.BeginFrame();
            // ---- 标题栏 ----
            GUILayout.BeginHorizontal(Ui.TitleBar, GUILayout.Height(36));
            GUILayout.Label(Ui.Col("◆", Skin.BrassDeep) + " " + Ui.B(Loc.T("管理员面板")), Ui.Header, GUILayout.ExpandWidth(false));
            GUILayout.Label("PROBABLY STOLEN  ·  ADMIN", Ui.Subtitle, GUILayout.ExpandWidth(false));
            GUILayout.FlexibleSpace();
            if (Game.InRun)
            {
                PlayerStore p = PlayerStore.Instance;
                int ev = p.secData?.evidenceLevel ?? 0;
                string sep = Ui.Col("  │  ", Skin.Line);
                GUILayout.Label(Ui.Col(Loc.T("第 "), Ui.Dim) + StoreStation.Instance.dayCounter + Ui.Col(Loc.T(" 天"), Ui.Dim) + sep + Ui.Col(Loc.T("资金 "), Ui.Dim) + Ui.Col(p.playerCash.ToString("N0"), Ui.Accent)
                    + sep + Ui.Col(Loc.T("人情 "), Ui.Dim) + p.wildFavor + sep + Ui.Col(Loc.T("证据 "), Ui.Dim) + Ui.Col(ev + "%", ev > 50 ? Ui.Bad : Ui.Text)
                    + (Locks.Count > 0 ? sep + Ui.Col("🔒 " + Locks.Count, Ui.Info) : ""), Ui.Label, GUILayout.ExpandWidth(false));
            }
            else GUILayout.Label(Ui.Col(Loc.T("主菜单 · 局外设置可用，进入存档后开放局内功能"), Ui.Warn), Ui.Label, GUILayout.ExpandWidth(false));
            GUILayout.Space(12);
            if (GUILayout.Button(Loc.En ? "中文" : "EN", Ui.ButtonSmall, GUILayout.Width(46))) { Loc.En = !Loc.En; GUI.FocusControl(null); }
            Ui.Hint("Language / 语言", Loc.En ? "切换到中文界面。" : "Switch the panel to English.");
            if (GUILayout.Button("A−", Ui.ButtonSmall, GUILayout.Width(34))) { FontSize = Mathf.Max(10, FontSize - 1); Settings.SetInt("font_size", FontSize); }
            Ui.Hint(Loc.T("字号"), Loc.T("减小字号"));
            if (GUILayout.Button("A+", Ui.ButtonSmall, GUILayout.Width(34))) { FontSize = Mathf.Min(24, FontSize + 1); Settings.SetInt("font_size", FontSize); }
            Ui.Hint(Loc.T("字号"), Loc.T("增大字号"));
            if (GUILayout.Button("✕", Ui.ButtonDanger, GUILayout.Width(34))) { Visible = false; SaveWin(); }
            Ui.Hint(Loc.T("关闭"), Loc.T("关闭面板（热键 ") + ToggleKey + Loc.T(" 可再次打开）"));
            GUILayout.EndHorizontal();

            float hintH = 74;
            GUILayout.BeginHorizontal();
            // ---- 侧栏 ----
            sideScroll = GUILayout.BeginScrollView(sideScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, Ui.PanelDark, GUILayout.Width(156), GUILayout.Height(win.height - 38 - hintH));
            GUILayout.Space(4);
            for (int i = 0; i < TabNames.Length; i++)
            {
                if (GUILayout.Button(Loc.T(TabNames[i]), i == tab ? Ui.TabButtonOn : Ui.TabButton)) { tab = i; contentScroll = Vector2.zero; GUI.FocusControl(null); }
                Ui.Hint(TabNames[i], TabHints[i]);
            }
            GUILayout.EndScrollView();

            // ---- 内容 ----
            GUILayout.Space(6);
            contentScroll = GUILayout.BeginScrollView(contentScroll, GUILayout.Height(win.height - 38 - hintH));
            GUILayout.Space(6);
            GUILayout.BeginVertical(GUILayout.MaxWidth(win.width - 190));
            try { DrawTab(tab); }
            catch (Exception e) { GUILayout.Label(Ui.Col(Loc.T("此页绘制出错：") + e.Message, Ui.Bad), Ui.LabelWrap); Debug.LogException(e); }
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndHorizontal();

            // ---- 说明栏 ----
            Ui.GoldLine(true);
            GUILayout.BeginVertical(Ui.HintBar, GUILayout.Height(hintH));
            if (!string.IsNullOrEmpty(Ui.HoverTitle) || !string.IsNullOrEmpty(Ui.HoverText))
            {
                GUILayout.Label(Ui.Col("◆ ", Skin.BrassDeep) + Ui.Col(Ui.HoverTitle ?? "", Skin.BrassLight), Ui.Label);
                GUILayout.Label(Ui.HoverText ?? "", Ui.LabelWrap);
            }
            else GUILayout.Label(Ui.Col(Loc.T("ⓘ 把鼠标移到任何按钮、参数名或数值上，这里会解释它的含义、影响和原版默认值。🔒 = 锁定该数值。"), Ui.Dim), Ui.LabelWrap);
            GUILayout.EndVertical();

            // ---- 缩放手柄 ----
            Rect handle = new Rect(win.width - 18, win.height - 18, 18, 18);
            GUI.Label(handle, Ui.Col("◢", Skin.BrassDeep), Ui.LabelDim);
            Event e2 = Event.current;
            if (e2.type == EventType.MouseDown && handle.Contains(e2.mousePosition)) { resizing = true; resizeStart = GUIUtility.GUIToScreenPoint(e2.mousePosition); resizeStartRect = win; e2.Use(); }
            if (resizing)
            {
                if (e2.type == EventType.MouseDrag)
                {
                    Vector2 cur = GUIUtility.GUIToScreenPoint(e2.mousePosition);
                    float sc = EffectiveScale;
                    win.width = Mathf.Max(760, resizeStartRect.width + (cur.x - resizeStart.x) / sc);
                    win.height = Mathf.Max(460, resizeStartRect.height + (cur.y - resizeStart.y) / sc);
                    e2.Use();
                }
                if (e2.type == EventType.MouseUp || e2.rawType == EventType.MouseUp) { resizing = false; SaveWin(); }
            }
            Ui.EndFrame();
            GUI.DragWindow(new Rect(0, 0, win.width, 38));
        }

        void DrawTab(int t)
        {
            bool needsRun = t != 12 && t != 14 && t != 15 && t != 16 && t != 18;
            if (needsRun && !Game.InRun)
            {
                Ui.H1(TabNames[t]);
                Ui.Para(Ui.Col(Loc.T("此功能需要进入一局游戏（读档或开始新游戏）后才能使用。"), Ui.Warn));
                Ui.Para(Loc.T("在主菜单可用：难度规则、局外/开局、容器尺寸、作弊开关、日志与设置。"));
                return;
            }
            switch (t)
            {
                case 0: TabOverview.Draw(); break;
                case 1: TabGodView.Draw(); break;
                case 2: TabTrade.Draw(); break;
                case 3: TabItems.Draw(); break;
                case 4: TabRelations.Draw(); break;
                case 5: TabRequirements.Draw(); break;
                case 6: TabClients.Draw(); break;
                case 7: TabEvents.Draw(); break;
                case 8: TabFactions.Draw(); break;
                case 9: TabEconomy.Draw(); break;
                case 10: TabSecurity.Draw(); break;
                case 11: TabHealth.Draw(); break;
                case 12: TabDifficulty.Draw(); break;
                case 13: TabUpgrades.Draw(); break;
                case 14: TabMeta.Draw(); break;
                case 15: TabContainers.Draw(); break;
                case 16: TabCheats.Draw(); break;
                case 17: TabAdvanced.Draw(); break;
                case 18: TabSettings.Draw(); break;
            }
        }

        public static void GoTo(int t) { if (Instance != null) { Instance.tab = t; Instance.contentScroll = Vector2.zero; } }
    }
}
