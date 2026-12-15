using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>IMGUI 组件库：深色主题、中文字体、悬停说明、数值输入缓冲、锁定按钮。</summary>
    public static class Ui
    {
        public static GUIStyle Label, LabelDim, LabelSmall, LabelWrap, Header, SubHeader, Mono, Value, ValueGood, ValueBad, ValueWarn,
            Button, ButtonPrimary, ButtonDanger, ButtonSmall, TabButton, TabButtonOn, TextField, ToggleStyle, Panel, PanelDark, Section,
            Window, HintBar, Badge;

        public static Font Font;
        public static float LabelWidth = 230f;

        // 当前帧鼠标悬停的说明（显示在底部说明栏）
        public static string HoverTitle, HoverText;
        static string nextHoverTitle, nextHoverText;

        static readonly Dictionary<string, string> buffers = new Dictionary<string, string>();
        static int idCounter;
        static bool inited;

        // 语义色：都从游戏调色板提亮而来，在深靛紫底上保持柔和、不刺眼
        public static readonly Color Accent = Skin.Brass;
        public static readonly Color Good = new Color(0.6f, 0.78f, 0.42f);
        public static readonly Color Bad = new Color(0.9f, 0.45f, 0.4f);
        public static readonly Color Warn = new Color(0.92f, 0.76f, 0.4f);
        public static readonly Color Dim = Skin.Muted;
        public static readonly Color Text = Skin.Parchment;
        public static readonly Color Info = new Color(0.47f, 0.74f, 0.82f);

        public static GUIStyle Slot, Seg, SegOn, TitleBar, Subtitle, SectionTitle, CheckLabel;
        static Texture2D checkOff, checkOn, checkOffHi, checkOnHi;

        public static void Init(int fontSize)
        {
            if (inited && Font != null && Font.fontSize == fontSize) return;
            inited = true;
            try { Font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Arial" }, fontSize); }
            catch { Font = null; }

            Color edge = Skin.Edge, panel = Skin.Panel, hi = Skin.PanelHi;
            Color C(int r, int g, int b, float a = 1f) => new Color(r / 255f, g / 255f, b / 255f, a);

            // 普通按钮：靛紫斜面；悬停提亮、描边转黄铜；按下内凹；"选中"态是暗黄铜（分段选择、开关按钮用）
            Texture2D btn = Skin.Bevel(hi, panel, edge, C(80, 72, 120), C(24, 20, 40));
            Texture2D btnHover = Skin.Bevel(C(58, 51, 90), C(44, 38, 70), C(96, 72, 44), C(104, 94, 148), C(30, 25, 50));
            Texture2D btnDown = Skin.Bevel(C(30, 26, 48), C(40, 35, 62), edge, C(20, 16, 34), C(52, 46, 80));
            Texture2D btnOn = Skin.Bevel(C(86, 64, 44), C(64, 46, 32), C(120, 84, 40), C(130, 100, 64), C(40, 28, 18));
            Texture2D btnOnHover = Skin.Bevel(C(104, 78, 52), C(78, 56, 38), Skin.BrassDeep, C(156, 120, 78), C(46, 32, 20));
            // 主按钮：黄铜；危险按钮：酒红
            Texture2D prim = Skin.Bevel(C(222, 174, 104), C(166, 114, 52), C(64, 40, 16), C(250, 224, 172), C(122, 80, 34));
            Texture2D primHover = Skin.Bevel(C(238, 196, 128), C(188, 134, 64), C(64, 40, 16), Color.white, C(134, 90, 40));
            Texture2D primDown = Skin.Bevel(C(160, 110, 50), C(196, 146, 78), C(64, 40, 16), C(120, 80, 34), C(222, 180, 114));
            Texture2D danger = Skin.Bevel(C(132, 54, 62), C(98, 38, 50), C(36, 12, 20), C(176, 92, 96), C(66, 24, 34));
            Texture2D dangerHover = Skin.Bevel(C(160, 68, 76), C(120, 48, 60), C(36, 12, 20), C(206, 118, 120), C(76, 28, 38));

            Label = Make(null, Text, fontSize); Label.alignment = TextAnchor.MiddleLeft; Label.padding = new RectOffset(2, 2, 3, 3);
            LabelDim = Make(Label, Dim, fontSize - 1);
            LabelSmall = Make(Label, Dim, fontSize - 2);
            LabelWrap = Make(Label, Text, fontSize); LabelWrap.wordWrap = true; LabelWrap.richText = true;
            Header = Make(Label, Accent, fontSize + 3); Header.fontStyle = FontStyle.Bold; Header.padding = new RectOffset(2, 2, 6, 4);
            SubHeader = Make(Label, Skin.BrassLight, fontSize + 1); SubHeader.fontStyle = FontStyle.Bold;
            SectionTitle = Make(Label, Skin.BrassLight, fontSize); SectionTitle.fontStyle = FontStyle.Bold; SectionTitle.padding = new RectOffset(2, 2, 2, 1);
            Subtitle = Make(Label, C(120, 112, 150), fontSize - 3); Subtitle.padding = new RectOffset(2, 2, 9, 2);
            Mono = Make(Label, C(180, 196, 214), fontSize - 1); Mono.wordWrap = true; Mono.richText = true;
            Value = Make(Label, Text, fontSize); Value.richText = true; Value.wordWrap = true;
            ValueGood = Make(Label, Good, fontSize); ValueBad = Make(Label, Bad, fontSize); ValueWarn = Make(Label, Warn, fontSize);

            Button = MakeButton(btn, btnHover, btnDown, Text, fontSize);
            SetOn(Button, btnOn, btnOnHover, Skin.BrassLight);
            ButtonSmall = MakeButton(btn, btnHover, btnDown, Text, fontSize - 2); ButtonSmall.padding = new RectOffset(7, 7, 3, 3);
            SetOn(ButtonSmall, btnOn, btnOnHover, Skin.BrassLight);
            ButtonPrimary = MakeButton(prim, primHover, primDown, C(36, 22, 10), fontSize); ButtonPrimary.fontStyle = FontStyle.Bold;
            ButtonPrimary.hover.textColor = ButtonPrimary.active.textColor = C(24, 14, 6);
            SetOn(ButtonPrimary, prim, primHover, C(36, 22, 10));
            ButtonDanger = MakeButton(danger, dangerHover, btnDown, C(240, 214, 210), fontSize);

            // 侧栏：未选中是透明的，悬停淡淡一层；选中左侧一道黄铜竖条
            TabButton = MakeButton(null, Skin.LeftBar(C(70, 62, 108), C(48, 42, 76, 0.9f), C(34, 29, 54, 0.2f)), Skin.LeftBar(Skin.BrassDeep, C(56, 46, 70), C(34, 29, 54, 0.2f)), Dim, fontSize);
            TabButton.alignment = TextAnchor.MiddleLeft; TabButton.padding = new RectOffset(14, 6, 7, 7); TabButton.margin = new RectOffset(0, 0, 1, 1); TabButton.hover.textColor = Text;
            Texture2D tabOn = Skin.LeftBar(Skin.Brass, C(78, 58, 46, 0.95f), C(40, 33, 56, 0.3f));
            TabButtonOn = MakeButton(tabOn, tabOn, tabOn, Skin.BrassLight, fontSize);
            TabButtonOn.alignment = TextAnchor.MiddleLeft; TabButtonOn.padding = new RectOffset(14, 6, 7, 7); TabButtonOn.margin = TabButton.margin; TabButtonOn.fontStyle = FontStyle.Bold;

            // 分页标签：文字 + 选中下划线
            Seg = MakeButton(null, Skin.Underline(C(90, 80, 130), C(48, 42, 76, 0.6f)), Skin.Underline(Skin.BrassDeep, C(48, 42, 76, 0.8f)), Dim, fontSize);
            Seg.padding = new RectOffset(10, 10, 5, 7); Seg.margin = new RectOffset(0, 2, 2, 0); Seg.hover.textColor = Text;
            Texture2D segOn = Skin.Underline(Skin.Brass, C(86, 64, 44, 0.45f));
            SegOn = MakeButton(segOn, segOn, segOn, Skin.BrassLight, fontSize);
            SegOn.padding = Seg.padding; SegOn.margin = Seg.margin; SegOn.fontStyle = FontStyle.Bold;

            TextField = new GUIStyle(GUI.skin.textField) { font = Font, fontSize = fontSize };
            TextField.normal.background = Skin.Inset(Skin.Ink, Skin.Line, edge);
            TextField.hover.background = Skin.Inset(Skin.Ink, C(96, 86, 140), edge);
            TextField.focused.background = Skin.Inset(C(22, 17, 34), Skin.BrassDeep, edge);
            TextField.normal.textColor = Text; TextField.focused.textColor = Color.white; TextField.hover.textColor = Text;
            TextField.padding = new RectOffset(7, 7, 4, 4); TextField.border = new RectOffset(3, 3, 3, 3);

            // 复选框：方框自己画（见 Check），这里只管文字和留出左边的位置
            checkOff = Skin.Check(false, false); checkOn = Skin.Check(true, false); checkOffHi = Skin.Check(false, true); checkOnHi = Skin.Check(true, true);
            ToggleStyle = Make(Label, Text, fontSize); ToggleStyle.padding = new RectOffset(22, 4, 3, 3);
            ToggleStyle.hover.textColor = Color.white; ToggleStyle.onNormal.textColor = Skin.BrassLight; ToggleStyle.onHover.textColor = Skin.BrassLight;
            ToggleStyle.onActive.textColor = Skin.BrassLight; ToggleStyle.active.textColor = Text;

            Texture2D sect = Skin.Bevel(C(37, 32, 59), C(31, 27, 50), C(14, 10, 24), C(58, 51, 90), C(24, 20, 40));
            Panel = new GUIStyle { normal = { background = Skin.Flat(C(39, 34, 62), C(18, 14, 30)) }, border = new RectOffset(3, 3, 3, 3), padding = new RectOffset(9, 9, 6, 6), margin = new RectOffset(0, 0, 2, 2) };
            PanelDark = new GUIStyle { normal = { background = Skin.Flat(C(21, 17, 34), C(12, 9, 21), false) }, border = new RectOffset(3, 3, 3, 3), padding = new RectOffset(6, 6, 6, 6) };
            Section = new GUIStyle { normal = { background = sect }, border = new RectOffset(3, 3, 3, 3), padding = new RectOffset(12, 12, 8, 11), margin = new RectOffset(0, 0, 4, 8) };
            Window = new GUIStyle { normal = { background = Skin.Framed(Skin.Wall, edge, C(96, 74, 52)) }, border = new RectOffset(3, 3, 3, 3), padding = new RectOffset(2, 2, 2, 2) };
            TitleBar = new GUIStyle { normal = { background = Skin.Underline(C(118, 88, 56), C(32, 27, 51)) }, border = new RectOffset(0, 0, 0, 3), padding = new RectOffset(10, 8, 3, 4) };
            HintBar = new GUIStyle { normal = { background = Skin.Flat(Skin.Ink, Skin.Ink, false) }, border = new RectOffset(3, 3, 3, 3), padding = new RectOffset(12, 12, 7, 6) };
            Badge = Make(Label, Skin.BrassLight, fontSize - 2); Badge.normal.background = Skin.Flat(C(52, 42, 60), C(110, 80, 50)); Badge.border = new RectOffset(3, 3, 3, 3);
            Badge.padding = new RectOffset(6, 6, 1, 1); Badge.alignment = TextAnchor.MiddleCenter;
            // 物品格子：像游戏背包里的格子，深色内凹，悬停描黄铜边
            Slot = new GUIStyle { border = new RectOffset(3, 3, 3, 3) };
            Slot.normal.background = Skin.Inset(C(20, 16, 33), C(52, 46, 82), Skin.Edge);
            Slot.hover.background = Skin.Inset(C(30, 25, 46), Skin.BrassDeep, Skin.Edge);
            Slot.active.background = Skin.Inset(C(40, 32, 44), Skin.Brass, Skin.Edge);
        }

        static void SetOn(GUIStyle s, Texture2D on, Texture2D onHover, Color text)
        {
            s.onNormal.background = on; s.onHover.background = onHover; s.onActive.background = onHover; s.onFocused.background = on;
            s.onNormal.textColor = text; s.onHover.textColor = Color.white; s.onActive.textColor = Color.white; s.onFocused.textColor = text;
        }

        static GUIStyle Make(GUIStyle baseStyle, Color c, int size)
        {
            GUIStyle s = baseStyle != null ? new GUIStyle(baseStyle) : new GUIStyle();
            s.font = Font; s.fontSize = size; s.normal.textColor = c; s.richText = true;
            return s;
        }

        static GUIStyle MakeButton(Texture2D n, Texture2D h, Texture2D a, Color tc, int size)
        {
            GUIStyle s = new GUIStyle { font = Font, fontSize = size, alignment = TextAnchor.MiddleCenter, richText = true };
            s.normal.background = n; s.hover.background = h; s.active.background = a; s.focused.background = n;
            s.normal.textColor = tc; s.hover.textColor = Skin.BrassLight; s.active.textColor = Color.white; s.focused.textColor = tc;
            s.border = new RectOffset(3, 3, 3, 3);
            s.padding = new RectOffset(10, 10, 5, 5); s.margin = new RectOffset(2, 2, 2, 2);
            return s;
        }

        /// <summary>复选框：游戏风格的小方框 + 文字；整行可点。</summary>
        public static bool Check(bool v, string text, params GUILayoutOption[] opts)
        {
            bool r = GUILayout.Toggle(v, Loc.T(text), ToggleStyle, opts);
            if (Event.current.type == EventType.Repaint)
            {
                Rect last = GUILayoutUtility.GetLastRect();
                bool hover = last.Contains(Event.current.mousePosition);
                Rect box = new Rect(last.x + 3, last.y + Mathf.Round((last.height - 14) / 2), 14, 14);
                GUI.DrawTexture(box, v ? (hover ? checkOnHi : checkOn) : (hover ? checkOffHi : checkOff));
            }
            return r;
        }

        public static Texture2D Tex(Color c)
        {
            Texture2D t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }

        // ---------- 帧管理 ----------
        public static void BeginFrame() { idCounter = 0; if (Event.current.type == EventType.Layout) { nextHoverTitle = null; nextHoverText = null; } }
        public static void EndFrame() { if (Event.current.type == EventType.Repaint) { HoverTitle = nextHoverTitle; HoverText = nextHoverText; } }

        /// <summary>给上一个控件挂说明；鼠标悬停时显示在底部说明栏。</summary>
        public static void Hint(string title, string text)
        {
            if (string.IsNullOrEmpty(text) && string.IsNullOrEmpty(title)) return;
            if (Event.current.type == EventType.Repaint && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
            { nextHoverTitle = Loc.T(title); nextHoverText = Loc.T(text); }
        }
        public static void Hint(Doc d) { if (d != null) Hint(d.Title, d.Describe()); }

        public static string Col(string s, Color c) => "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + s + "</color>";
        public static string B(string s) => "<b>" + s + "</b>";

        // ---------- 布局 ----------
        public static void H1(string t) { GUILayout.Label(Loc.T(t), Header); }
        public static void H2(string t, string hint = null) { GUILayout.Label(Loc.T(t), SubHeader); if (hint != null) Hint(t, hint); }
        public static void Note(string t) { GUILayout.Label(Loc.T(t), LabelSmall); }
        public static void Para(string t) { GUILayout.Label(Loc.T(t), LabelWrap); }
        public static void Sep() { GUILayout.Space(4); GoldLine(); GUILayout.Space(4); }
        static Texture2D sepTex, goldTex;
        static Texture2D SepTex => sepTex ?? (sepTex = Skin.Hairline(new Color(0.55f, 0.5f, 0.78f, 0.35f)));
        static Texture2D GoldTex => goldTex ?? (goldTex = Skin.Hairline(new Color(Skin.Brass.r, Skin.Brass.g, Skin.Brass.b, 0.55f)));

        /// <summary>两端渐隐的细线：gold = 黄铜（标题下、栏目分界），否则淡紫。</summary>
        public static void GoldLine(bool gold = false)
        {
            Rect r = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(r, gold ? GoldTex : SepTex);
        }

        public static void BeginSection(string title, string desc = null)
        {
            GUILayout.BeginVertical(Section);
            if (title != null)
            {
                GUILayout.Label(Col("◆", Skin.BrassDeep) + " " + Loc.T(title), SectionTitle);
                if (desc != null) Hint(title, desc);
                GoldLine(true);
                GUILayout.Space(3);
            }
            if (desc != null) GUILayout.Label(Loc.T(desc), LabelSmall);
        }
        public static void EndSection() { GUILayout.EndVertical(); }

        public static bool Btn(string text, string hint = null, GUIStyle style = null, params GUILayoutOption[] opts)
        {
            bool r = GUILayout.Button(Loc.T(text), style ?? Button, opts);
            if (hint != null) Hint(StripTags(text), hint);
            return r;
        }

        public static bool Toggle(bool v, string label, string hint = null)
        {
            bool r = Check(v, label);
            if (hint != null) Hint(label, hint);
            return r;
        }

        public static string StripTags(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('<') < 0) return s;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(); bool tag = false;
            foreach (char c in s) { if (c == '<') tag = true; else if (c == '>') tag = false; else if (!tag) sb.Append(c); }
            return sb.ToString();
        }

        // ---------- 文本/数值输入 ----------
        static string NextId(string key) { idCounter++; return "ap_" + key + "_" + idCounter; }

        public static string TextInput(string key, string value, params GUILayoutOption[] opts)
        {
            string id = NextId(key);
            GUI.SetNextControlName(id);
            return GUILayout.TextField(value ?? "", TextField, opts);
        }

        /// <summary>带缓冲的数值输入：聚焦时保留用户正在输入的文本，解析成功才回写。</summary>
        public static bool NumberInput(string key, string current, Func<string, bool> tryApply, float width = 110f)
        {
            string id = NextId(key);
            bool focused = GUI.GetNameOfFocusedControl() == id;
            if (!focused || !buffers.TryGetValue(id, out string buf)) buf = current;
            GUI.SetNextControlName(id);
            string edited = GUILayout.TextField(buf, TextField, GUILayout.Width(width));
            buffers[id] = edited;
            if (edited != buf && edited != current) return tryApply(edited);
            return false;
        }

        public static bool LockButton(string lockKey, Func<object> getter, Action<object> setter, string label)
        {
            if (lockKey == null) return false;
            bool locked = Locks.IsLocked(lockKey);
            bool now = GUILayout.Toggle(locked, locked ? "🔒" : "🔓", ButtonSmall, GUILayout.Width(30));
            Hint(Loc.T("锁定数值"), Loc.T("锁定后本插件每帧把该值强制写回为当前值，游戏逻辑无法改变它（例如锁定资金=无限钱）。再次点击解锁。锁定在本次游戏运行期间有效。"));
            if (now != locked)
            {
                if (now) Locks.Lock(lockKey, label, getter, setter); else Locks.Unlock(lockKey);
            }
            return now;
        }

        // ---------- 行控件 ----------
        static void RowLabel(string label, Doc doc, string raw)
        {
            string text = doc != null && !string.IsNullOrEmpty(doc.Title) ? doc.Title : label;
            GUILayout.Label(Loc.T(text), Label, GUILayout.Width(LabelWidth));
            Hint(doc != null ? Loc.T(doc.Title) + (raw != null ? "  (" + raw + ")" : "") : label, doc != null ? doc.Describe() : (raw != null ? Loc.T("字段：") + raw + Loc.T("\n（暂无人工说明，可参考字段名含义；修改前建议先记下原值）") : null));
        }

        public static void IntRow(string label, int value, Action<int> set, Doc doc = null, string raw = null, int step = 1, int bigStep = 0, string lockKey = null, int? min = null, int? max = null, bool showDefault = true)
        {
            if (lockKey != null) { var s0 = set; set = v => { s0(v); Locks.Refresh(lockKey, v); }; }
            GUILayout.BeginHorizontal();
            RowLabel(label, doc, raw);
            NumberInput(raw ?? label, value.ToString(CultureInfo.InvariantCulture), s =>
            {
                if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) { set(Clamp(v, min, max)); return true; }
                return false;
            });
            if (bigStep > 0 && GUILayout.Button("−" + bigStep, ButtonSmall, GUILayout.Width(52))) set(Clamp(value - bigStep, min, max));
            if (GUILayout.Button("−", ButtonSmall, GUILayout.Width(26))) set(Clamp(value - step, min, max));
            if (GUILayout.Button("+", ButtonSmall, GUILayout.Width(26))) set(Clamp(value + step, min, max));
            if (bigStep > 0 && GUILayout.Button("+" + bigStep, ButtonSmall, GUILayout.Width(52))) set(Clamp(value + bigStep, min, max));
            if (lockKey != null) LockButton(lockKey, () => value, o => set((int)o), doc?.Title ?? label);
            if (showDefault && doc?.Vanilla != null) { GUILayout.Label(Loc.T("默认 ") + doc.Vanilla, LabelSmall, GUILayout.Width(90)); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        static int Clamp(int v, int? min, int? max) { if (min.HasValue && v < min.Value) v = min.Value; if (max.HasValue && v > max.Value) v = max.Value; return v; }

        public static void LongRow(string label, long value, Action<long> set, Doc doc = null, string raw = null, string lockKey = null)
        {
            if (lockKey != null) { var s0 = set; set = v => { s0(v); Locks.Refresh(lockKey, v); }; }
            GUILayout.BeginHorizontal();
            RowLabel(label, doc, raw);
            NumberInput(raw ?? label, value.ToString(CultureInfo.InvariantCulture), s =>
            {
                if (long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long v)) { set(v); return true; }
                return false;
            });
            if (lockKey != null) LockButton(lockKey, () => value, o => set((long)o), doc?.Title ?? label);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        public static void FloatRow(string label, float value, Action<float> set, Doc doc = null, string raw = null, float step = 0.1f, string lockKey = null, bool showDefault = true)
        {
            if (lockKey != null) { var s0 = set; set = v => { s0(v); Locks.Refresh(lockKey, v); }; }
            GUILayout.BeginHorizontal();
            RowLabel(label, doc, raw);
            NumberInput(raw ?? label, value.ToString("0.###", CultureInfo.InvariantCulture), s =>
            {
                if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) && !float.IsNaN(v) && !float.IsInfinity(v)) { set(v); return true; }
                return false;
            });
            if (GUILayout.Button("−", ButtonSmall, GUILayout.Width(26))) set((float)Math.Round(value - step, 4));
            if (GUILayout.Button("+", ButtonSmall, GUILayout.Width(26))) set((float)Math.Round(value + step, 4));
            if (lockKey != null) LockButton(lockKey, () => value, o => set((float)o), doc?.Title ?? label);
            if (showDefault && doc?.Vanilla != null) GUILayout.Label(Loc.T("默认 ") + doc.Vanilla, LabelSmall, GUILayout.Width(90));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        public static void DoubleRow(string label, double value, Action<double> set, Doc doc = null, string raw = null, double step = 1, string lockKey = null)
        {
            if (lockKey != null) { var s0 = set; set = v => { s0(v); Locks.Refresh(lockKey, v); }; }
            GUILayout.BeginHorizontal();
            RowLabel(label, doc, raw);
            NumberInput(raw ?? label, value.ToString("0.###", CultureInfo.InvariantCulture), s =>
            {
                if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && !double.IsNaN(v) && !double.IsInfinity(v)) { set(v); return true; }
                return false;
            });
            if (GUILayout.Button("−", ButtonSmall, GUILayout.Width(26))) set(value - step);
            if (GUILayout.Button("+", ButtonSmall, GUILayout.Width(26))) set(value + step);
            if (lockKey != null) LockButton(lockKey, () => value, o => set((double)o), doc?.Title ?? label);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        public static void SliderRow(string label, float value, float min, float max, Action<float> set, Doc doc = null, string raw = null, bool whole = true, string lockKey = null)
            => SliderRow(label, (double)value, min, max, v => set((float)v), doc, raw, whole, lockKey);

        public static void SliderRow(string label, double value, float min, float max, Action<double> set, Doc doc = null, string raw = null, bool whole = true, string lockKey = null)
        {
            if (lockKey != null) { var s0 = set; set = v => { s0(v); Locks.Refresh(lockKey, v); }; }
            GUILayout.BeginHorizontal();
            RowLabel(label, doc, raw);
            float displayed = Mathf.Clamp((float)value, min, max);
            float next = GUILayout.HorizontalSlider(displayed, min, max, GUILayout.Width(220));
            if (next != displayed) set(whole ? Mathf.Round(next) : next);
            NumberInput(lockKey ?? raw ?? label, value.ToString(whole ? "0" : "R", CultureInfo.InvariantCulture), s =>
            {
                if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) || double.IsNaN(v) || double.IsInfinity(v))
                    return false;
                set(Math.Clamp(v, min, max));
                return true;
            }, whole ? 70f : 110f);
            if (lockKey != null) LockButton(lockKey, () => value, o => set((double)o), doc?.Title ?? label);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        public static void BoolRow(string label, bool value, Action<bool> set, Doc doc = null, string raw = null, string lockKey = null, bool showDefault = true)
        {
            if (lockKey != null) { var s0 = set; set = v => { s0(v); Locks.Refresh(lockKey, v); }; }
            GUILayout.BeginHorizontal();
            RowLabel(label, doc, raw);
            bool nv = Check(value, value ? Loc.T("是 / 开") : Loc.T("否 / 关"), GUILayout.Width(110));
            if (nv != value) set(nv);
            if (lockKey != null) LockButton(lockKey, () => value, o => set((bool)o), doc?.Title ?? label);
            if (showDefault && doc?.Vanilla != null) GUILayout.Label(Loc.T("默认 ") + doc.Vanilla, LabelSmall, GUILayout.Width(90));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        public static void StringRow(string label, string value, Action<string> set, Doc doc = null, string raw = null)
        {
            GUILayout.BeginHorizontal();
            RowLabel(label, doc, raw);
            string nv = TextInput(raw ?? label, value, GUILayout.Width(260));
            if (nv != (value ?? "")) set(nv);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        public static void InfoRow(string label, string value, string hint = null, GUIStyle style = null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T(label), LabelDim, GUILayout.Width(LabelWidth));
            if (hint != null) Hint(label, hint);
            GUILayout.Label(value ?? "—", style ?? Value);
            if (hint != null) Hint(label, hint);
            GUILayout.EndHorizontal();
        }

        public static int Tabs(int selected, string[] labels, int perRow = 0)
        {
            int result = selected;
            int n = labels.Length; int per = perRow <= 0 ? n : perRow;
            GUILayout.Space(2);
            for (int i = 0; i < n; i++)
            {
                if (i % per == 0) GUILayout.BeginHorizontal();
                if (GUILayout.Button(Loc.T(labels[i]), i == selected ? SegOn : Seg)) result = i;
                if (i % per == per - 1 || i == n - 1) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            GoldLine();
            GUILayout.Space(6);
            return result;
        }

        /// <summary>单选按钮组：选中的一项显示为按下的黄铜态（替代 SelectionGrid，后者在自定义样式下看不出选中）。</summary>
        public static int Choice(int selected, string[] labels, int perRow, GUIStyle style)
        {
            int result = selected, n = labels.Length, per = Math.Max(1, perRow);
            for (int i = 0; i < n; i++)
            {
                if (i % per == 0) GUILayout.BeginHorizontal();
                if (GUILayout.Toggle(i == selected, Loc.T(labels[i]), style) && i != selected) result = i;
                if (i % per == per - 1 || i == n - 1) GUILayout.EndHorizontal();
            }
            return result;
        }

        /// <summary>按布局占一块位置并画图标。</summary>
        public static void DrawSprite(Sprite sprite, float w, float h)
        {
            Rect r = GUILayoutUtility.GetRect(w, h, GUILayout.Width(w), GUILayout.Height(h));
            DrawSpriteIn(r, sprite);
        }

        /// <summary>
        /// 在指定矩形里等比画图标。只在 Repaint 阶段画：Layout 阶段拿到的矩形是占位的 1×1，
        /// 以前网格视图在 BeginArea 里按那个尺寸排版，图标被画成一个点，看上去就是"不显示"。
        /// </summary>
        public static void DrawSpriteIn(Rect r, Sprite sprite)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture tex = sprite != null ? Safe.Get(() => (Texture)sprite.texture) : null;
            if (tex == null) { GUI.Label(r, "?", LabelDim); return; }
            Rect tr = Safe.Get(() => sprite.textureRect, sprite.rect); // 紧密打包的图集取不到 textureRect，退回 rect
            Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            float aspect = tr.width / Mathf.Max(1f, tr.height);
            Rect fit;
            if (aspect > r.width / r.height) { float nh = r.width / aspect; fit = new Rect(r.x, r.y + (r.height - nh) / 2, r.width, nh); }
            else { float nw = r.height * aspect; fit = new Rect(r.x + (r.width - nw) / 2, r.y, nw, r.height); }
            // 像素画：按整数倍放大最清晰
            float k = Mathf.Floor(Mathf.Min(fit.width / Mathf.Max(1f, tr.width), fit.height / Mathf.Max(1f, tr.height)));
            if (k >= 1f) { float nw = tr.width * k, nh = tr.height * k; fit = new Rect(Mathf.Round(r.center.x - nw / 2), Mathf.Round(r.center.y - nh / 2), nw, nh); }
            GUI.DrawTextureWithTexCoords(fit, tex, uv);
        }
    }
}
