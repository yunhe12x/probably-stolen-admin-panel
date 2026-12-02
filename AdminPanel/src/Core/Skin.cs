using UnityEngine;

namespace AdminPanel
{
    /// <summary>
    /// 面板皮肤：颜色取自游戏自己的调色板（RenderHandler.ColorPalette 的深靛紫、羊皮纸白、黄铜橙），
    /// 贴图在运行时用像素画出来——1 像素描边、顶部高光、底部暗线、四角各切掉一个像素，
    /// 点采样放大后和游戏的像素风格一致。所有贴图按九宫格拉伸（GUIStyle.border = 3）。
    /// </summary>
    public static class Skin
    {
        static Color C(int r, int g, int b, float a = 1f) => new Color(r / 255f, g / 255f, b / 255f, a);

        // ---- 调色板 ----
        public static readonly Color Ink = C(17, 13, 29);          // 最深：输入框、说明栏
        public static readonly Color Wall = C(25, 21, 40);         // 窗口底色
        public static readonly Color Panel = C(34, 29, 54);        // 区块
        public static readonly Color PanelHi = C(45, 39, 70);
        public static readonly Color Line = C(70, 62, 108);        // 描边
        public static readonly Color Edge = C(10, 7, 18);          // 外描边
        public static readonly Color Brass = C(214, 166, 96);      // 主题色：黄铜
        public static readonly Color BrassLight = C(240, 208, 150);
        public static readonly Color BrassDeep = C(150, 100, 44);
        public static readonly Color Parchment = C(226, 219, 199); // 正文
        public static readonly Color Muted = C(148, 143, 172);     // 次要文字

        // ---- 贴图 ----
        const int W = 8, H = 36;

        static Texture2D New(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            return t;
        }

        /// <summary>斜面块：外描边 + 顶部高光 + 底部暗线 + 纵向渐变，四角切像素。</summary>
        public static Texture2D Bevel(Color top, Color bottom, Color border, Color hi, Color lo, bool cut = true)
        {
            var t = New(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    bool edgeX = x == 0 || x == W - 1, edgeY = y == 0 || y == H - 1;
                    Color c;
                    if (cut && edgeX && edgeY) c = Color.clear;
                    else if (edgeX || edgeY) c = border;
                    else if (y == H - 2) c = hi;
                    else if (y == 1) c = lo;
                    else c = Color.Lerp(bottom, top, (y - 1f) / (H - 3f));
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }

        public static Texture2D Flat(Color fill, Color border, bool cut = true) => Bevel(fill, fill, border, fill, fill, cut);

        /// <summary>内凹：顶部一行阴影（输入框、复选框、凹槽）。</summary>
        public static Texture2D Inset(Color fill, Color border, Color shadow) => Bevel(fill, fill, border, shadow, fill, false);

        /// <summary>双线框：外描边 + 一圈细的点缀色（窗口的"描金边"）。</summary>
        public static Texture2D Framed(Color fill, Color outer, Color inner)
        {
            var t = New(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, W - 1 - x), Mathf.Min(y, H - 1 - y));
                    bool corner = (x == 0 || x == W - 1) && (y == 0 || y == H - 1);
                    t.SetPixel(x, y, corner ? Color.clear : d == 0 ? outer : d == 1 ? inner : fill);
                }
            t.Apply();
            return t;
        }

        /// <summary>左侧一道竖条（侧栏选中项）。</summary>
        public static Texture2D LeftBar(Color bar, Color fillL, Color fillR)
        {
            var t = New(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    t.SetPixel(x, y, x < 3 ? bar : Color.Lerp(fillL, fillR, (x - 3f) / (W - 4f)));
            t.Apply();
            return t;
        }

        /// <summary>底部一道横线（分页标签选中项）。</summary>
        public static Texture2D Underline(Color line, Color fill)
        {
            var t = New(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    t.SetPixel(x, y, y < 2 ? line : fill);
            t.Apply();
            return t;
        }

        /// <summary>两端渐隐的细线（分隔线）。</summary>
        public static Texture2D Hairline(Color c)
        {
            var t = new Texture2D(64, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int x = 0; x < 64; x++)
            {
                float k = Mathf.Clamp01(Mathf.Min(x, 63 - x) / 14f);
                t.SetPixel(x, 0, new Color(c.r, c.g, c.b, c.a * k));
            }
            t.Apply();
            return t;
        }

        /// <summary>复选框（14×14）：内凹方框，选中时中间一块黄铜。</summary>
        public static Texture2D Check(bool on, bool hover)
        {
            const int n = 14;
            var t = New(n, n);
            Color border = hover ? BrassDeep : Line;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    bool edge = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                    bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                    Color c = corner ? Color.clear : edge ? border : y == n - 2 ? Edge : Ink;
                    if (on && x >= 4 && x <= n - 5 && y >= 4 && y <= n - 5) c = y == n - 5 ? BrassLight : Brass;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return t;
        }

        static GUISkin skin;
        static int skinFont = -1;

        /// <summary>
        /// 面板专用 GUISkin：滚动条、滑块、输入框都要靠皮肤里的同名样式（例如 xxxThumb）才能换外观，
        /// 所以在 OnGUI 开头换上、结尾换回，不影响游戏或其它插件。
        /// </summary>
        public static GUISkin Get(Font font, int fontSize)
        {
            if (skin != null && skinFont == fontSize) return skin;
            skinFont = fontSize;
            GUISkin d = GUI.skin;
            var s = ScriptableObject.CreateInstance<GUISkin>();
            s.hideFlags = HideFlags.HideAndDontSave;
            s.font = font;

            GUIStyle Copy(GUIStyle src) { var g = new GUIStyle(src) { font = font }; return g; }
            void Bg(GUIStyle g, Texture2D n, Texture2D h = null, Texture2D a = null)
            {
                g.normal.background = n; g.hover.background = h ?? n; g.active.background = a ?? h ?? n; g.focused.background = n;
                g.onNormal.background = n; g.onHover.background = h ?? n; g.onActive.background = a ?? h ?? n; g.onFocused.background = n;
                g.border = new RectOffset(3, 3, 3, 3);
            }

            s.box = Copy(d.box); Bg(s.box, Flat(Panel, Line)); s.box.normal.textColor = Parchment;
            s.label = Copy(d.label); s.label.normal.textColor = Parchment; s.label.fontSize = fontSize; s.label.richText = true;
            s.button = Copy(d.button); Bg(s.button, Bevel(PanelHi, Panel, Edge, C(78, 70, 118), C(26, 22, 42)));
            s.button.normal.textColor = Parchment; s.button.hover.textColor = BrassLight; s.button.fontSize = fontSize;
            s.toggle = Copy(d.toggle); s.toggle.normal.textColor = Parchment;
            s.textField = Copy(d.textField); Bg(s.textField, Inset(Ink, Line, Edge), Inset(Ink, C(96, 86, 140), Edge)); s.textField.focused.background = Inset(C(22, 17, 34), BrassDeep, Edge);
            s.textField.normal.textColor = Parchment; s.textField.focused.textColor = Color.white; s.textField.hover.textColor = Parchment; s.textField.fontSize = fontSize;
            s.textArea = Copy(s.textField);
            s.window = Copy(d.window); Bg(s.window, Framed(Wall, Edge, C(92, 72, 54)));
            s.scrollView = Copy(d.scrollView); s.scrollView.normal.background = null;

            // 细滚动条：深色槽 + 靛紫滑块，悬停变黄铜；去掉上下箭头
            Texture2D track = Flat(C(15, 11, 25, 0.85f), C(15, 11, 25, 0.85f), false);
            Texture2D thumb = Bevel(C(84, 76, 126), C(66, 59, 102), Edge, C(110, 100, 156), C(48, 42, 76));
            Texture2D thumbHi = Bevel(C(176, 132, 74), C(140, 98, 48), Edge, BrassLight, BrassDeep);
            s.verticalScrollbar = Copy(d.verticalScrollbar); Bg(s.verticalScrollbar, track); s.verticalScrollbar.fixedWidth = 9; s.verticalScrollbar.margin = new RectOffset(2, 0, 0, 0); s.verticalScrollbar.padding = new RectOffset(0, 0, 0, 0);
            s.verticalScrollbarThumb = Copy(d.verticalScrollbarThumb); Bg(s.verticalScrollbarThumb, thumb, thumbHi, thumbHi); s.verticalScrollbarThumb.fixedWidth = 9;
            s.verticalScrollbarUpButton = Copy(d.verticalScrollbarUpButton); Bg(s.verticalScrollbarUpButton, null); s.verticalScrollbarUpButton.fixedHeight = 0; s.verticalScrollbarUpButton.fixedWidth = 0;
            s.verticalScrollbarDownButton = Copy(d.verticalScrollbarDownButton); Bg(s.verticalScrollbarDownButton, null); s.verticalScrollbarDownButton.fixedHeight = 0; s.verticalScrollbarDownButton.fixedWidth = 0;
            s.horizontalScrollbar = Copy(d.horizontalScrollbar); Bg(s.horizontalScrollbar, track); s.horizontalScrollbar.fixedHeight = 9; s.horizontalScrollbar.padding = new RectOffset(0, 0, 0, 0);
            s.horizontalScrollbarThumb = Copy(d.horizontalScrollbarThumb); Bg(s.horizontalScrollbarThumb, thumb, thumbHi, thumbHi); s.horizontalScrollbarThumb.fixedHeight = 9;
            s.horizontalScrollbarLeftButton = Copy(d.horizontalScrollbarLeftButton); Bg(s.horizontalScrollbarLeftButton, null); s.horizontalScrollbarLeftButton.fixedHeight = 0; s.horizontalScrollbarLeftButton.fixedWidth = 0;
            s.horizontalScrollbarRightButton = Copy(d.horizontalScrollbarRightButton); Bg(s.horizontalScrollbarRightButton, null); s.horizontalScrollbarRightButton.fixedHeight = 0; s.horizontalScrollbarRightButton.fixedWidth = 0;

            // 滑块：细凹槽 + 黄铜旋钮
            s.horizontalSlider = Copy(d.horizontalSlider); Bg(s.horizontalSlider, Inset(Ink, Line, Edge)); s.horizontalSlider.fixedHeight = 6; s.horizontalSlider.margin = new RectOffset(4, 4, 9, 9);
            s.horizontalSliderThumb = Copy(d.horizontalSliderThumb);
            Bg(s.horizontalSliderThumb, Bevel(Brass, BrassDeep, Edge, BrassLight, C(110, 70, 30)), Bevel(BrassLight, Brass, Edge, Color.white, BrassDeep));
            s.horizontalSliderThumb.fixedWidth = 10; s.horizontalSliderThumb.fixedHeight = 16; s.horizontalSliderThumb.margin = new RectOffset(0, 0, -5, 0);
            s.verticalSlider = Copy(d.verticalSlider); s.verticalSliderThumb = Copy(d.verticalSliderThumb);

            s.customStyles = d.customStyles;
            s.settings.cursorColor = Brass;
            s.settings.selectionColor = new Color(Brass.r, Brass.g, Brass.b, 0.35f);
            s.settings.doubleClickSelectsWord = d.settings.doubleClickSelectsWord;
            s.settings.tripleClickSelectsLine = d.settings.tripleClickSelectsLine;
            return skin = s;
        }
    }
}
