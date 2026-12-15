using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>
    /// 常驻局势提示（不打开面板也显示）：当前顾客的特殊身份（通缉犯/改造人/安保/判决警官/事件顾客…）、
    /// 他柜台上的问题货（赝品/赃物/违禁/隐藏缺陷）、他会识破你的哪些货、讲价成功率、接下来几位顾客、你自身的持货风险。
    /// </summary>
    public static class StatusHud
    {
        public static readonly Flag Enabled = new Flag("hud_on", Loc.T("显示常驻局势提示"), Loc.T("屏幕角落的小窗：当前顾客是否通缉犯/改造人/安保、柜台上的赝品赃物、他会识破的货、讲价成功率、后面几位顾客、你持有的赃物违禁数量。不打开面板也一直显示。"), true);
        public static KeyCode Key = (KeyCode)Settings.GetInt("hud_key", (int)KeyCode.F6);
        public static bool Collapsed = Settings.GetBool("hud_collapsed", false);
        public static Rect Rect = new Rect(Settings.GetFloat("hud_x", 12), Settings.GetFloat("hud_y", 120), 400, 0);
        const float Width = 400;

        static List<string> lines = new List<string>();
        const string SellMarker = "\u0001SELL";
        static List<Trade.Sellable> sellList = new List<Trade.Sellable>();
        static List<Trade.Sellable> specialList = new List<Trade.Sellable>();
        static Dictionary<Trade.Sellable, int> sellCats = new Dictionary<Trade.Sellable, int>();
        static int unreachable;
        static bool sellExpanded;
        static List<GameItem> unowned = new List<GameItem>();

        /// <summary>0 = 可卖  1 = 买不起/已买过  2 = 会被识破隐藏缺陷。</summary>
        static int SellCat(StoreClient c, Trade.Sellable s)
            => Safe.Get(() => Trade.WillExposeDefect(c, s.Item)) ? 2 : (s.Affordable && s.Reason == null ? 0 : 1);

        /// <summary>逐件列出顾客想要的库存：颜色 = 分类，后面写在哪；关着的箱子里的标「未打开」，点「定位」打开箱子并让物品闪烁。</summary>
        static void DrawSellList()
        {
            if (sellList.Count == 0 && specialList.Count == 0) return;
            int show = sellExpanded ? 12 : 4;
            foreach (var s in sellList.Take(show))
            {
                if (s.Item == null) continue;
                int cat = sellCats.TryGetValue(s, out int v) ? v : 0;
                Color col = cat == 0 ? Highlighter.Want : cat == 1 ? Highlighter.WantBlocked : Highlighter.Scam;
                bool visible = s.Where != null && s.Where.Visible;
                GUILayout.BeginHorizontal();
                GUILayout.Label("  " + Ui.Col("●", col) + " " + s.Item.name + (s.Item.unitCount > 1 ? "×" + s.Item.unitCount : "") + " " + Ui.Col("¥" + s.Price.ToString("N0"), Ui.Dim)
                    + "  " + Ui.Col((s.Where?.Text ?? "?") + (visible ? "" : Loc.T("（未打开）")), visible ? Ui.Dim : Ui.Warn), line);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(Loc.T("定位"), btn, GUILayout.Width(40))) { var it = s.Item; Safe.Run(Loc.T("定位"), () => Locator.Reveal(it)); }
                GUILayout.EndHorizontal();
            }
            int hidden = Math.Max(0, sellList.Count - 4) + Math.Max(0, specialList.Count - 3);
            if (hidden > 0 && GUILayout.Button(sellExpanded ? Loc.T("收起") : Loc.T("还有 ") + hidden + Loc.T(" 件…"), btn)) sellExpanded = !sellExpanded;

            // 特殊位置：他也想要，但不在正常库存里（不计入「可卖」），标明位置类型
            if (specialList.Count == 0) return;
            GUILayout.Label(Ui.Col(Loc.T("  特殊位置（不计入可卖，需要先拿出来）："), Ui.Dim), small);
            foreach (var s in specialList.Take(sellExpanded ? 12 : 3))
            {
                if (s.Item == null) continue;
                string kind = s.Where?.Kind ?? Loc.T("其它位置");
                GUILayout.BeginHorizontal();
                GUILayout.Label("  " + Ui.Col("●", Ui.Dim) + " " + Ui.Col("[" + kind + "]", KindColor(kind)) + " " + s.Item.name + (s.Item.unitCount > 1 ? "×" + s.Item.unitCount : "")
                    + "  " + Ui.Col(s.Where?.Text ?? "?", Ui.Dim), line);
                GUILayout.FlexibleSpace();
                if (s.Where != null && s.Where.CanReveal)
                {
                    if (GUILayout.Button(Loc.T("定位"), btn, GUILayout.Width(40))) { var it = s.Item; Safe.Run(Loc.T("定位"), () => Locator.Reveal(it)); }
                }
                else GUILayout.Label(Ui.Col(Loc.T("打不开"), Ui.Dim), small, GUILayout.Width(40));
                GUILayout.EndHorizontal();
            }
            if (specialList.Count > 3 && !sellExpanded) GUILayout.Label(Ui.Col(Loc.T("  …共 ") + specialList.Count + Loc.T(" 件，点上面的「还有…」展开"), Ui.Dim), small);
        }

        /// <summary>特殊位置类型的颜色：垃圾桶灰褐、机器/插槽蓝、夜间背包紫、售货机青、其余灰。</summary>
        static Color KindColor(string kind)
        {
                if (kind == Loc.T("垃圾桶")) return new Color(0.75f, 0.62f, 0.5f);
                if (kind == Loc.T("机器里") || kind == Loc.T("插槽里")) return new Color(0.5f, 0.72f, 1f);
                if (kind == Loc.T("夜间地点背包")) return new Color(0.78f, 0.6f, 1f);
                if (kind == Loc.T("自动售货机") || kind == Loc.T("饮料机")) return new Color(0.4f, 0.85f, 0.85f);
                if (kind == Loc.T("档案夹")) return new Color(0.9f, 0.85f, 0.55f);
                return Ui.Dim;
        }
        static string title = "";
        static float nextCompute;
        static GUIStyle bg, line, head, small, btn;
        static int styleFont;

        public static bool ShouldShow => Enabled && Game.InRun;

        internal static void Reset()
        {
            nextCompute = 0;
            title = "";
            lines.Clear();
            sellList.Clear();
            specialList.Clear();
            sellCats.Clear();
            unowned = new List<GameItem>();
            sellExpanded = false;
        }

        public static void Tick()
        {
            if (Input.GetKeyDown(Key)) Enabled.Set(!Enabled);
            if (!ShouldShow) return;
            float now = Time.realtimeSinceStartup;
            if (now < nextCompute) return;
            nextCompute = now + 0.5f;
            Safe.Run(Loc.T("局势提示"), Compute);
        }

        // ---------------- 计算（每 0.5 秒）----------------
        static void Compute()
        {
            var L = new List<string>();
            sellList = new List<Trade.Sellable>(); specialList = new List<Trade.Sellable>(); sellCats = new Dictionary<Trade.Sellable, int>(); unreachable = 0;
            StoreClient c = Game.CurrentClient;
            if (c == null) { title = Loc.T("◆ 局势提示 — 柜台前没有顾客"); }
            else
            {
                string budget = c.useClientBudget ? Safe.Get(() => c.GetBudget()).ToString("N0") : Loc.T("不限");
                title = "◆ " + (c.displayName ?? c.identifier) + "  " + Ui.Col(Game.IntentName(c.clientIntent), Ui.Accent) + Loc.T("  预算 ") + Ui.Col(budget, Ui.Good);
                L.Add(Ui.Col(Game.FactionName(c.clientFaction), Ui.Info) + Rep(c.clientFaction));
                Identity(c, L);
                if (Safe.Get(() => c.IsClientBuying())) Buying(c, L);
                if (Safe.Get(() => c.IsClientSelling())) Selling(c, L);
            }

            var q = Game.Queue;
            if (q.Count > 0)
            {
                L.Add(Ui.Col(Loc.T("— 接下来（共 ") + q.Count + Loc.T(" 人）—"), Ui.Dim));
                for (int i = 0; i < Math.Min(3, q.Count); i++)
                {
                    StoreClient n = q[i];
                    string tags = string.Join(" ", ShortBadges(n));
                    L.Add(Ui.Col("#" + (i + 1), Ui.Dim) + " " + (n.displayName ?? n.identifier) + "  " + Ui.Col(Game.IntentName(n.clientIntent), Ui.Dim)
                          + (n.useClientBudget ? "  " + Ui.Col("¥" + Safe.Get(() => n.GetBudget()).ToString("N0"), Ui.Dim) : "") + (tags.Length > 0 ? "  " + tags : ""));
                }
            }

            OwnRisk(c, L);
            unowned = Game.UnownedInStorage();
            if (Highlighter.HoverSummary != null) L.Add("🔍 " + Highlighter.HoverSummary);
            lines = L;
        }

        static string Rep(string faction)
        {
            StoreReputation r = Safe.Get(() => StoreReputation.GetStoreReputation(faction));
            if (r == null) return "";
            double v = Safe.Get(() => r.GetReputationExact());
            return Loc.T("  声望 ") + Ui.Col(v.ToString("0.###"), v < 0 ? Ui.Bad : Ui.Text);
        }

        static void Identity(StoreClient c, List<string> L)
        {
            if (c.isWanted)
            {
                int bm = Trade.BlackmailChance(c);
                L.Add(Ui.Col(Loc.T("⚠ 通缉犯") + (c.isStealthWanted ? Loc.T("（隐匿：与通缉海报对不上）") : "") + (string.IsNullOrEmpty(c.realName) ? "" : Loc.T(" 真名 ") + c.realName), Ui.Bad)
                      + Loc.T("  举报赏金 ") + c.reportReward + (bm >= 0 ? Loc.T("，勒索成功率 ") + bm + "%" : ""));
            }
            if (c.isAug) L.Add(Ui.Col(Loc.T("⚠ 伪装改造人 T") + c.augTier + (c.isAugScanned ? Loc.T("（已扫描）") : Loc.T("（未扫描）")), Ui.Bad) + Loc.T("  拒绝一切讲价"));
            if (c.isSentenceOfficer) L.Add(Ui.Col(Loc.T("⚖ 判决警官：来执行对你的判决"), Ui.Bad));
            else if (c.isSecurity) L.Add(Ui.Col(Loc.T("🛡 安保人员") + (c.isLazyInspector ? Loc.T("（懒惰检查员，检查草率）") : ""), Ui.Warn) + Loc.T("  注意柜台/店内的违禁品与赃物"));
            if (!string.IsNullOrEmpty(c.eventSourceId)) L.Add(Ui.Col(Loc.T("★ 事件顾客：讲价/勒索成功率 +15%"), Ui.Info));
            if (c.IsClientAddict) L.Add(Ui.Col(Loc.T("成瘾者"), Ui.Warn));
            if (c.alwaysRejectBadBargain && !c.isAug) L.Add(Ui.Col(Loc.T("拒绝一切讲价"), Ui.Warn));
            if (c.noAcceptingContraband) L.Add(Ui.Col(Loc.T("不收违禁品"), Ui.Warn));
            // 原版讲价面板不看真实身份（威胁永远显示 100%），这里直接给结论
            if (!c.isSecurity && (Safe.Get(() => c.IsClientBuying()) || Safe.Get(() => c.IsClientSelling())))
            {
                int bm = Trade.BlackmailChance(c);
                L.Add(Loc.T("威胁改造人 ") + (c.isAug ? Ui.Col(Loc.T("必成功"), Ui.Good) : Ui.Col(Loc.T("必失败"), Ui.Bad))
                      + Loc.T("　勒索 ") + (bm < 0 ? Ui.Col(Loc.T("必失败"), Ui.Bad) : Ui.Col(bm + "%", bm >= 70 ? Ui.Good : Ui.Warn)));
            }
        }

        static void Buying(StoreClient c, List<string> L)
        {
            string want = Game.TagList(c.clientBuyingTagList);
            if (c.clientBuyingIdList != null && c.clientBuyingIdList.Count > 0) want += (want.Length > 0 && want != "—" ? Loc.T("；") : "") + string.Join(Loc.T("、"), c.clientBuyingIdList.Select(ItemCatalog.NameOf));
            L.Add(Loc.T("想买：") + Ui.Col(want, Ui.Good));
            // 只统计能拿去卖的（Trade 已排除垃圾桶、机器里的零件、夜间背包等），并逐件列出位置
            var list = Trade.WhatClientBuys(c);
            sellCats = list.ToDictionary(s => s, s => SellCat(c, s));
            sellList = list.OrderBy(s => sellCats[s]).ThenByDescending(s => s.Price).ToList();
            unreachable = Trade.UnreachableWanted;
            specialList = Trade.Special.ToList();
            int nWant = sellCats.Values.Count(v => v == 0), nBlocked = sellCats.Values.Count(v => v == 1), nScam = sellCats.Values.Count(v => v == 2);
            var parts = new List<string>();
            if (nWant > 0) parts.Add(Ui.Col(Loc.T("可卖 ") + nWant, Highlighter.Want));
            if (nBlocked > 0) parts.Add(Ui.Col(Loc.T("买不起/已买过 ") + nBlocked, Highlighter.WantBlocked));
            if (nScam > 0) parts.Add(Ui.Col(Loc.T("会被识破 ") + nScam, Highlighter.Scam));
            if (unreachable > 0) parts.Add(Ui.Col(Loc.T("特殊位置 ") + unreachable, Ui.Dim));
            L.Add(Loc.T("你的库存：") + (parts.Count > 0 ? string.Join("  ", parts) : Ui.Col(Loc.T("没有他想要的"), Ui.Dim)));
            L.Add(SellMarker); // 窗口绘制时在这里逐件列出（名字、位置、定位按钮）
            if (c.clientNegociationCheck != null && c.clientNegociationCheck.Count > 0)
                L.Add(Loc.T("他会检查：") + Ui.Col(string.Join(Loc.T("、"), c.clientNegociationCheck.Select(ItemTruth.ToolName)), Ui.Warn) + Ui.Col(Loc.T("（隐藏缺陷会被揭穿，−1 声望）"), Ui.Dim));
            int exposedOnCounter = Game.CounterItems(true).Concat(Game.CounterItems(false))
                .Count(i => Safe.Get(() => GeneralHelper.IsItemOwned(i)) && Safe.Get(() => Trade.WillExposeDefect(c, i)));
            if (exposedOnCounter > 0) L.Add(Ui.Col(Loc.T("⚠ 柜台上有 ") + exposedOnCounter + Loc.T(" 件你的货会被他识破"), Highlighter.Scam));
            if (!c.isAug && !c.alwaysRejectBadBargain && c.isBargainAvailable)
                L.Add(Loc.T("加价成功率：") + string.Join("  ", Trade.BargainOdds(c).Select(o => o.Percent + "%→" + Ui.Col(o.Accept + "%", o.Accept >= 70 ? Ui.Good : o.Accept >= 40 ? Ui.Warn : Ui.Bad))));
        }

        static void Selling(StoreClient c, List<string> L)
        {
            var goods = Game.CounterItems(true).Concat(Game.CounterItems(false)).Where(i => !Safe.Get(() => GeneralHelper.IsItemOwned(i))).ToList();
            if (goods.Count == 0) { L.Add(Ui.Col(Loc.T("他要卖货（还没放上柜台）"), Ui.Dim)); return; }
            var bad = new List<string>();
            foreach (var it in goods)
            {
                var problems = Issues.Kinds(Issues.Of(it)).Where(k => Issues.Def(k).Bad).Select(k => Ui.Col(Issues.Def(k).Name, Issues.Def(k).Color)).ToList();
                if (problems.Count > 0) bad.Add("  · " + it.name + Loc.T("：") + string.Join(Loc.T("，"), problems));
            }
            L.Add(Loc.T("他的货 ") + goods.Count + Loc.T(" 件") + (bad.Count > 0 ? Loc.T("，") + Ui.Col(bad.Count + Loc.T(" 件有问题（红框）"), Ui.Bad) : Ui.Col(Loc.T("，全部干净"), Ui.Good)));
            L.AddRange(bad.Take(6));
            if (bad.Count > 6) L.Add(Ui.Col(Loc.T("  …另有 ") + (bad.Count - 6) + Loc.T(" 件，见面板「上帝视角→柜台物品」"), Ui.Dim));
        }

        /// <summary>把真相条目压成几个字：赝品 / 赃物 / 违禁 / 隐藏缺陷 / 有毒…</summary>
        static string Short(TruthLine l) => l.Kind ?? Ui.StripTags(l.Label);

        static IEnumerable<string> ShortBadges(StoreClient n)
        {
            if (n.isWanted) yield return Ui.Col(Loc.T("[通缉]"), Ui.Bad);
            if (n.isAug) yield return Ui.Col(Loc.T("[改造人]"), Ui.Bad);
            if (n.isSentenceOfficer) yield return Ui.Col(Loc.T("[判决]"), Ui.Bad);
            else if (n.isSecurity) yield return Ui.Col(Loc.T("[安保]"), Ui.Warn);
            if (!string.IsNullOrEmpty(n.eventSourceId)) yield return Ui.Col(Loc.T("[事件]"), Ui.Info);
        }

        static void OwnRisk(StoreClient c, List<string> L)
        {
            PlayerStore p = PlayerStore.Instance;
            int days = Safe.Get(() => p.storeClientManager.dayUntilInspection, 99);
            bool alert = (c != null && (c.isSecurity || c.isSentenceOfficer)) || days <= 1;
            if (!alert) return;
            int stolen = 0, contra = 0, exposed = 0;
            foreach (var it in Game.OwnedItems())
            {
                if (Safe.Get(() => StolenHelper.IsStolenItem(it))) stolen++;
                if (Safe.Get(() => ContrabandHelper.IsContraband(it))) { contra++; if (!Safe.Get(() => ContrabandHelper.IsConcealedFromInspection(it))) exposed++; }
            }
            L.Add(Ui.Col(Loc.T("— 你的风险 —"), Ui.Dim));
            L.Add(Loc.T("持有赃物 ") + Ui.Col(stolen.ToString(), stolen > 0 ? Ui.Bad : Ui.Good) + Loc.T("，违禁品 ") + Ui.Col(contra.ToString(), contra > 0 ? Ui.Bad : Ui.Good)
                  + (contra > 0 ? Loc.T("（") + Ui.Col(exposed + Loc.T(" 件未藏匿"), exposed > 0 ? Ui.Bad : Ui.Good) + Loc.T("）") : "") + Loc.T("   证据 ") + Safe.Get(() => p.secData.evidenceLevel) + "%"
                  + (days <= 1 ? "   " + Ui.Col(days <= 0 ? Loc.T("今天安保检查！") : Loc.T("明天安保检查"), Ui.Bad) : ""));
        }

        // ---------------- 绘制 ----------------
        static void Styles()
        {
            if (bg != null && styleFont == AdminHost.FontSize) return;
            styleFont = AdminHost.FontSize;
            // 与面板同一套皮肤：半透明深靛紫底 + 描金边，标题黄铜色
            Color w = Skin.Wall;
            bg = new GUIStyle { normal = { background = Skin.Framed(new Color(w.r, w.g, w.b, 0.93f), Skin.Edge, new Color(0.38f, 0.29f, 0.2f, 0.9f)) }, border = new RectOffset(3, 3, 3, 3), padding = new RectOffset(10, 10, 5, 8) };
            line = new GUIStyle(Ui.Value) { fontSize = Math.Max(10, styleFont - 1), padding = new RectOffset(1, 1, 1, 1) };
            head = new GUIStyle(Ui.Value) { fontSize = styleFont, fontStyle = FontStyle.Bold, padding = new RectOffset(1, 1, 3, 3) };
            head.normal.textColor = Skin.BrassLight;
            small = new GUIStyle(Ui.LabelSmall) { wordWrap = true };
            btn = new GUIStyle(Ui.ButtonSmall) { padding = new RectOffset(5, 5, 2, 2) };
        }

        /// <summary>在 AdminHost.OnGUI 的缩放矩阵内调用；返回窗口区域（未缩放坐标）用于点击遮挡。</summary>
        public static Rect Draw()
        {
            Styles();
            Rect.width = Width; Rect.height = 0;
            Rect = GUILayout.Window(0x48554400, Rect, DrawWindow, GUIContent.none, bg, GUILayout.Width(Width));
            return Rect;
        }

        static void DrawWindow(int id)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(title, head);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(Collapsed ? "▼" : "▲", btn, GUILayout.Width(24))) { Collapsed = !Collapsed; Settings.SetBool("hud_collapsed", Collapsed); Settings.Save(); }
            if (GUILayout.Button("✕", btn, GUILayout.Width(24))) Enabled.Set(false);
            GUILayout.EndHorizontal();
            if (!Collapsed)
            {
                Ui.GoldLine(true);
                GUILayout.Space(3);
                foreach (var l in lines)
                {
                    if (l == SellMarker) DrawSellList();
                    else GUILayout.Label(l, line);
                }
                var last = Recall.Last;
                if (last != null && Game.CurrentClient != last.Client && !Game.Queue.Contains(last.Client))
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(Loc.T("↩ 刚走：") + last.Name + (last.GoodsCount > 0 ? Ui.Col(Loc.T("（带着 ") + last.GoodsCount + Loc.T(" 件货）"), Ui.Info) : ""), line);
                    GUILayout.FlexibleSpace();
                    GUI.enabled = Recall.CanRecall() == null;
                    if (GUILayout.Button(Loc.T("叫回来"), btn, GUILayout.Width(60))) Safe.Run(Loc.T("叫回"), () => Recall.Bring(last, false));
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
                if (unowned.Count > 0)
                {
                    var d = Issues.Def(IssueKind.NotOwned);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(Ui.Col("[" + d.Mark + "]", d.Color) + Loc.T(" 你的箱子里有 ") + Ui.Col(unowned.Count + Loc.T(" 件"), Ui.Bad) + Loc.T("不属于你（红框，不计价不能卖）：")
                        + Ui.Col(string.Join(Loc.T("、"), unowned.Take(3).Select(i => i.name)) + (unowned.Count > 3 ? "…" : ""), Ui.Dim), line);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button(Loc.T("定位"), btn, GUILayout.Width(40))) { var it = unowned[0]; Safe.Run(Loc.T("定位"), () => Locator.Reveal(it)); }
                    if (GUILayout.Button(Loc.T("认领"), btn, GUILayout.Width(40))) { Safe.Run(Loc.T("认领"), () => Game.ClaimUnowned()); unowned.Clear(); }
                    GUILayout.EndHorizontal();
                }
                if (Highlighter.AnyOn)
                {
                    GUILayout.Label(Loc.T("角标  ") + Ui.Col("┏┛", Highlighter.Want) + Loc.T("想买 ") + Ui.Col("┏┛", Highlighter.WantBlocked) + Loc.T("买不起 ") + Ui.Col("┏┛", Highlighter.Scam) + Loc.T("会被识破 ")
                        + Ui.Col("┏┛", Highlighter.RelTool) + Loc.T("工具 ") + Ui.Col("┏┛", Highlighter.RelRecipe) + Loc.T("配方/投料 ") + Ui.Col("┏┛", Highlighter.RelSame) + Loc.T("同种"), small);
                    GUILayout.Label(Loc.T("标记  ") + string.Join(" ", Issues.Defs.Where(d => d.Show).Select(d => Ui.Col("[" + d.Mark + "]", d.Color) + d.Name)), small);
                }
                GUILayout.Label(Ui.Col(Key + Loc.T(" 显示/隐藏此窗   ") + AdminHost.ToggleKey + Loc.T(" 打开面板   拖动标题栏移动"), Ui.Dim), small);
            }
            GUI.DragWindow(new Rect(0, 0, 10000, 26));
        }

        public static void SavePos()
        {
            Settings.SetFloat("hud_x", Rect.x); Settings.SetFloat("hud_y", Rect.y); Settings.Save();
        }
    }
}
