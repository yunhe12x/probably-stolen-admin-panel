using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    public class TruthLine
    {
        public string Label, Value; public Color Color; public bool Important;
        /// <summary>问题类别的简称（赝品/赃物/违禁/隐藏缺陷/数值造假/有毒…），给 HUD 汇总用；非问题为 null。</summary>
        public string Kind;
        /// <summary>来自 Issues 的问题条目；普通信息行为 null。</summary>
        public Issue Issue;
        public bool IsProblem => Issue != null && Issue.Def.Bad;
        public TruthLine(string l, string v, Color c, bool imp = false, string kind = null) { Label = l; Value = v; Color = c; Important = imp; Kind = kind; }
    }

    /// <summary>物品真相分析：把游戏隐藏的信息（真伪、赃物、违禁、隐藏特征、彩票结果、真实价值）翻译成可读文字。</summary>
    public static class ItemTruth
    {
        static readonly string[] SymbolNames = { "?", Loc.T("★特殊(大奖)"), Loc.T("符号2"), Loc.T("符号3"), Loc.T("符号4"), Loc.T("符号5") };

        public static List<TruthLine> Analyze(GameItem it, bool full)
        {
            var L = new List<TruthLine>();
            if (it == null) return L;
            void Add(string l, string v, Color c, bool imp = false) { if (!string.IsNullOrEmpty(v)) L.Add(new TruthLine(l, v, c, imp)); }

            // ---- 价值 ----
            long cur = Safe.Get(() => it.GetCurrentValue(false), -1);
            long retail = Safe.Get(() => it.GetCurrentValue(true), -1);
            long nego = Safe.Get(() => it.GetNegociatedValue(), -1);
            long baseV = Safe.Get(() => it.GetBaseValue(), -1);
            // 价值游戏提示框里已有；默认只在议价价与当前价不同时显示，展开时给出全部
            if (full) Add(Loc.T("价值 基础/当前/零售"), baseV + " / " + cur + " / " + retail, Ui.Dim);
            if (nego >= 0 && nego != cur) Add(Loc.T("议价成交价"), nego + Loc.T("（当前价值 ") + cur + Loc.T("）"), Ui.Info);

            // ---- 问题与惊喜：统一来自 Issues，与格子标记、提示框、小窗一致 ----
            foreach (var iss in Issues.Of(it))
            {
                if (iss.Kind == IssueKind.Prize) continue; // 彩票/刮刮乐下面有完整的一行
                var d = iss.Def;
                L.Add(new TruthLine("[" + d.Mark + "] " + d.Name, iss.Detail, d.Color, true, d.Name) { Issue = iss });
            }

            // ---- 展开时：其余公开特征、正品确认 ----
            if (full && it.itemFeatures != null)
                foreach (ItemFeature f in it.itemFeatures)
                {
                    if (f == null || f.isDisabled || Hidden(f) != HiddenKind.None) continue;
                    string cat = Safe.Get(() => f.GetCategory(), "");
                    if (GenuineCategories.Contains(cat))
                    {
                        if (f.realCondition != null && f.realCondition.identifier.StartsWith("genuine")) Add(Loc.T("真伪"), Loc.T("正品"), Ui.Good);
                        continue;
                    }
                    Add(FeatureName(f, cat), (Safe.Get(() => f.IsExposed()) ? Loc.T("已揭露：") : "") + Ui.StripTags(Safe.Get(() => f.GetBaseRealDisplay(), "")) + " " + Signed(Safe.Get(() => ShownMod(f))) + "%", Ui.Dim);
                }

            int rl = Safe.Get(() => ContrabandHelper.GetRestrictedLevel(it));
            if (rl > 0) Add(Loc.T("管制品"), Loc.T("管制等级 ") + rl, Ui.Warn);
            if (Safe.Get(() => GeneralHelper.IsHazardousWaste(it))) Add(Loc.T("危险废物"), Loc.T("需要按危险废物处理"), Ui.Warn);

            // ---- 彩票 / 刮刮乐 ----
            if (Safe.Get(() => it.IsTag("LOTTERY_TICKET_TAG")))
            {
                string num = Safe.Get(() => it.GetTagReadonly("LOTTERY_NUMBER_TAG").GetString());
                string win = Safe.Get(() => it.GetTagReadonly("LOTTERY_WINNING_NUMBER_TAG").GetString());
                int ed = Safe.Get(() => it.GetTagReadonly("LOTTERY_EDITION_TAG").GetInt());
                string res = Loc.En ? "Draw #" + ed + ", numbers " + num : "第 " + ed + " 期 号码 " + num;
                if (!string.IsNullOrEmpty(win))
                {
                    int m = Safe.Get(() => LotteryHelper.CountMatches(it, win));
                    res += Loc.T(" | 开奖 ") + win + Loc.T(" → 中 ") + m + Loc.T(" 个，奖金 ") + Safe.Get(() => LotteryHelper.GetPrizeForMatches(m));
                }
                else res += Loc.T(" | 未开奖");
                Add(Loc.T("彩票"), res, Ui.Info, true);
            }
            if (Safe.Get(() => it.IsTag("SCRATCHER_TAG")))
            {
                var syms = new List<int>(); var parts = new List<string>();
                for (int i = 1; i <= 3; i++)
                {
                    int s = Safe.Get(() => it.GetTagReadonly("SCRATCHER_SYMBOL" + i).GetInt());
                    int st = Safe.Get(() => it.GetTagReadonly("SCRATCHER_STATE" + i).GetInt());
                    syms.Add(s); parts.Add((s >= 0 && s < SymbolNames.Length ? SymbolNames[s] : s.ToString()) + (st == 1 ? Loc.T("(已刮)") : ""));
                }
                int prize = ScratchPrize(syms);
                Add(Loc.T("刮刮乐结果"), string.Join(" | ", parts) + Loc.T("  → 全刮开奖金 ") + prize + (prize == 0 ? Loc.T("（不中奖）") : ""), prize > 0 ? Ui.Good : Ui.Dim, true);
            }

            // ---- 鉴定真实值 ----
            // 各 GetCorrectValue 在物品不是对应类型时返回 0
            int app = Safe.Get(() => AppraisalHelper.GetCorrectBaseValue(it));
            if (app > 0) Add(Loc.T("鉴定·正确估值"), app + Loc.T("（鉴定委托填这个数最准）"), Ui.Good, true);
            int hand = Safe.Get(() => AppHandHelper.GetCorrectValue(it));
            if (hand > 0) Add(Loc.T("义手·正确价值"), hand.ToString(), Ui.Good, true);
            int nav = Safe.Get(() => AppNavHelper.GetCorrectValue(it));
            if (nav > 0) Add(Loc.T("导航处理器·正确价值"), nav.ToString(), Ui.Good, true);
            int plasma = Safe.Get(() => PlasmaHelper.GetCorrectValue(it));
            if (plasma > 0) Add(Loc.T("等离子电池·正确价值"), plasma.ToString(), Ui.Good, true);
            if (Safe.Get(() => it.IsTag("RIBWICH_TAG")))
                Add(Loc.T("Ribwich·正确价值"), Safe.Get(() => RibwichHelper.GetCorrectValue(it)).ToString(), Ui.Good, true);

            // ---- 化学 / 水 ----
            if (Safe.Get(() => ChemicalProductHelper.HasChemicalPurity(it))) Add(Loc.T("化学纯度"), Safe.Get(() => ChemicalProductHelper.GetPurity(it)).ToString("0.##") + "%", Ui.Info);
            if (Safe.Get(() => WaterHelper.GetTotalCapacityML(it)) > 0)
            {
                Add(Loc.T("水"), Safe.Get(() => WaterFeatureHelper.GetCurrentWaterDisplay(it)) + Loc.T("  纯度 ") + (Safe.Get(() => WaterHelper.GetWaterPurity(it)) / 100.0).ToString("0.00") + "%" + Loc.T("  容量 ") + Safe.Get(() => WaterHelper.GetCurrentCapacityML(it)) + "/" + Safe.Get(() => WaterHelper.GetTotalCapacityML(it)) + "mL", Ui.Info);
                if (Safe.Get(() => WaterFeatureHelper.IsLabelledHazardousWater(it))) Add(Loc.T("水标签"), Loc.T("已标注为危险水"), Ui.Warn);
            }
            if (Safe.Get(() => it.IsTag("LIQUID_CONTAINER_TAG") || it.IsTag("CHEM_ITEM_TAG")))
            {
                var parts = Safe.Get(() => Composition(it), new List<KeyValuePair<Liquid, int>>());
                long total = parts.Sum(p => (long)p.Value);
                if (total > 0)
                    foreach (var p in parts)
                    {
                        Liquid lq = p.Key;
                        string tags = "";
                        if (lq.identifier != "water")
                        {
                            if (lq.lethality > 0) tags += Loc.T("  致命");
                            if (lq.addictiveness > 0) tags += Loc.T("  成瘾");
                            if (lq.canBeRemovedByPurifier && lq.basePurifierRemoveAmount > 0) tags += Loc.T("  可净化");
                        }
                        Color c = lq.identifier == "water" ? Ui.Info : lq.lethality > 0 ? Ui.Bad : Ui.Warn;
                        Add(Loc.T("成分 · ") + Ui.StripTags(lq.displayName ?? lq.identifier),
                            (p.Value / 1000.0).ToString("0.###") + " mL  (" + (p.Value * 100.0 / total).ToString(p.Value * 100.0 / total < 1 ? "0.###" : "0.##") + "%)" + tags, c, lq.lethality > 0);
                    }
            }
            if (Safe.Get(() => FoodItemHelper.IsMeatFood(it)) || Safe.Get(() => it.IsTag("FOOD")))
            {
                string fr = Safe.Get(() => FoodItemHelper.GetFreshnessString(it));
                if (!string.IsNullOrEmpty(fr)) Add(Loc.T("新鲜度"), Ui.StripTags(fr), Ui.Info);
            }

            // ---- 归属 ----
            bool owned = Safe.Get(() => GeneralHelper.IsItemOwned(it));
            if (!owned) Add(Loc.T("归属"), Loc.T("不属于你（顾客/他人的货）"), Ui.Warn);
            if (full) Add(Loc.T("唯一号"), "#" + it.uniqueId, Ui.Dim);
            return L;
        }

        /// <summary>液体/化学品里每种成分的实际含量（µL），水排最前，其余按含量从多到少。</summary>
        public static List<KeyValuePair<Liquid, int>> Composition(GameItem it)
        {
            var r = new List<KeyValuePair<Liquid, int>>();
            foreach (Liquid lq in Liquid.Liquids)
            {
                int v = Safe.Get(() => it.GetTagReadonly(lq.currentPart).GetInt());
                if (v > 0) r.Add(new KeyValuePair<Liquid, int>(lq, v));
            }
            return r.OrderBy(p => p.Key.identifier == "water" ? 0 : 1).ThenByDescending(p => p.Value).ToList();
        }

        static readonly HashSet<string> GenuineCategories = new HashSet<string> { "CATEGORY_GENUINE_STAMP", "CATEGORY_GENUINE_CIGARETTE", "CATEGORY_GENUINE_INJECTOR" };

        /// <summary>把一项隐藏特征写成一句话："锈蚀：看起来「全新」，实际「生锈」，价值修正 +0% → −20%，可用「检查锈蚀」查出"。</summary>
        public static string DescribeHidden(ItemFeature f, string cat)
        {
            var h = Hidden(f);
            int fake = Safe.Get(() => ShownMod(f)), real = Safe.Get(() => f.GetActualValueModifier());
            string shown = Ui.StripTags(Safe.Get(() => f.GetBaseFakeDisplay(), "")), truth = Ui.StripTags(Safe.Get(() => f.GetBaseRealDisplay(), ""));
            string tool = InspectionToolName(f);
            string s = FeatureName(f, cat) + Loc.T("：");
            if (shown.Length > 0 && truth.Length > 0 && shown != truth) s += Loc.T("看起来「") + shown + Loc.T("」，实际「") + truth + Loc.T("」，");
            s += Loc.T("价值修正 ") + Signed(fake) + "% → " + Signed(real) + "%";
            s += h == HiddenKind.Upside ? Loc.T("（揭露后涨价）") : Loc.T("（揭露后降价）");
            if (!string.IsNullOrEmpty(tool)) s += Loc.T("，用「") + tool + Loc.T("」可查出");
            return s;
        }

        public enum HiddenKind { None, Defect, Upside }

        /// <summary>
        /// 该特征是否藏着真相：缺陷（实际比看起来差）/ 惊喜（实际更好）/ 无。
        /// 规则与游戏一致：isFeatureMatch 的特征（讲价加价/折扣、零售加价、威胁等）"所见即所得"，不算隐藏；
        /// 条件类比较表面/真实条件；其余比较"当前显示的修正"(GetCurrentValueMod) 与揭露后的真实修正。
        /// </summary>
        public static HiddenKind Hidden(ItemFeature f)
        {
            try
            {
                if (f == null || f.isDisabled || f.IsExposed()) return HiddenKind.None;
                if (f.useCondition)
                {
                    if (f.fakeCondition == null || f.realCondition == null || f.fakeCondition.identifier == f.realCondition.identifier) return HiddenKind.None;
                    if (f.IsRealFeatureCheaper()) return HiddenKind.Defect;
                    bool better = f.fakeCondition.modValue == 0 && f.realCondition.modValue == 0
                        ? f.realCondition.compareValue > f.fakeCondition.compareValue
                        : f.realCondition.modValue > f.fakeCondition.modValue;
                    return better ? HiddenKind.Upside : HiddenKind.None;
                }
                if (f.IsFeatureMatch() || !f.isExposable) return HiddenKind.None;
                int shown = f.GetCurrentValueMod(), real = f.GetActualValueModifier();
                if (shown == real) return HiddenKind.None;
                return real < shown ? HiddenKind.Defect : HiddenKind.Upside;
            }
            catch { }
            return HiddenKind.None;
        }

        /// <summary>当前显示的修正（未揭露时游戏按这个算价）。</summary>
        static int ShownMod(ItemFeature f) => f.useCondition ? f.fakeCondition?.modValue ?? 0 : f.GetCurrentValueMod();

        static readonly Dictionary<string, string> featureNames = new Dictionary<string, string>
        {
            {"CATEGORY_RUSTED",Loc.T("锈蚀")},{"CATEGORY_DENTED",Loc.T("凹痕")},{"CATEGORY_EXPIRED",Loc.T("过期")},{"CATEGORY_OPEN_BOX",Loc.T("开箱品")},{"CATEGORY_SECOND_HAND",Loc.T("二手")},
            {"CATEGORY_FRESHNESS",Loc.T("新鲜度")},{"CATEGORY_INGOT_PURITY",Loc.T("金属纯度")},{"CATEGORY_WATER_PURITY",Loc.T("水纯度")},{"CATEGORY_CHEMICAL_PURITY",Loc.T("化学纯度")},
            {"CATEGORY_MODULE_STUCK",Loc.T("模块卡死")},{"CATEGORY_FREE",Loc.T("赠品")},
        };

        static string FeatureName(ItemFeature f, string cat)
        {
            if (featureNames.TryGetValue(cat ?? "", out string n)) return n;
            // 其它类别用游戏自己的本地化文本（例如"折扣""零售加价"），取不到时用类别 ID
            string loc = Safe.Get(() => Ui.StripTags(f.GetBaseFakeDisplay()), "");
            return loc.Length > 0 && loc.Length <= 12 ? loc : (string.IsNullOrEmpty(cat) ? Loc.T("特征") : cat);
        }

        public static int ScratchPrize(List<int> s)
        {
            var g = s.GroupBy(x => x).Select(x => new { k = x.Key, n = x.Count() }).ToList();
            foreach (var x in g) if (x.n >= 3) return x.k == 1 ? 350 : 75;
            foreach (var x in g) if (x.n == 2) return x.k == 1 ? 30 : 10;
            return 0;
        }

        static string Signed(int v) => v > 0 ? "+" + v : v.ToString();

        public static string InspectionToolName(ItemFeature feature)
        {
            string tool = Safe.Get(() => feature.GetToolNeeded());
            // Metal purity check IDs belong to customer negotiations.
            return tool == NegociationHelper.CHECK_INGOT_FLASHLIGHT || tool == NegociationHelper.CHECK_INGOT_DETECTOR
                ? null
                : ToolName(tool);
        }

        public static string ToolName(string tool)
        {
            switch (tool)
            {
                case NegociationHelper.CHECK_INGOT_FLASHLIGHT: return Loc.T("检查金属锭低纯度");
                case NegociationHelper.CHECK_INGOT_DETECTOR: return Loc.T("检查金属锭纯度");
                case "CHECK_OPEN_BOX": return Loc.T("开箱检查");
                case "CHECK_RUST": return Loc.T("检查锈蚀");
                case "CHECK_DENTED": return Loc.T("检查凹痕");
                case "CHECK_EXPIRED": return Loc.T("检查过期");
                case "CHECK_FRESHNESS": return Loc.T("检查新鲜度");
                case "CHECK_WATER_FLASHLIGHT": return Loc.T("手电筒(水)");
                case "CHECK_WATER_STRIP": return Loc.T("试纸(水)");
            }
            return tool;
        }

        /// <summary>写到游戏原生 tooltip 中的精简版。</summary>
        public static void AppendToTooltip(RichTextBuilder b, GameItem it)
        {
            var lines = Analyze(it, false).Where(l => l.Important).ToList();
            if (lines.Count == 0) return;
            b.AddLine();
            b.AddLine(Loc.T("◆ 上帝视角"), true, RenderHandler.ColorPalette.Orange, bold: true);
            var explained = new HashSet<IssueKind>();
            foreach (var l in lines)
            {
                if (l.Issue != null)
                {
                    var d = l.Issue.Def;
                    b.AddLine(l.Label + Loc.T("：") + Ui.StripTags(l.Value), true, d.Palette);
                    // 每种问题附一句后果，说明这到底意味着什么
                    if (explained.Add(d.Kind)) b.AddLine("   → " + d.Effect, true, RenderHandler.ColorPalette.Gray);
                }
                else b.AddLine(l.Label + Loc.T("：") + Ui.StripTags(l.Value), true, l.Color == Ui.Good ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightCyan);
            }
        }
    }

    /// <summary>交易顾问：讲价成功率、哪些物品能卖给谁、预算是否够。公式直接取自 BargainUIManager。</summary>
    public static class Trade
    {
        public static readonly int[] Percents = { 10, 25, 50, 75 };
        static readonly int[] BudgetCut = { 10, 15, 20, 25 };

        public static int RepBonus(string faction, int divisor)
        {
            StoreReputation r = Safe.Get(() => StoreReputation.GetStoreReputation(faction));
            if (r == null) return 0;
            int n = r.GetReputation() / divisor;
            if (n < 0) n *= 2;
            return n;
        }

        /// <summary>
        /// 顾客会当场识破这件货（或它里面的东西）的隐藏缺陷吗。
        /// 游戏的 CanClientExposeAnyFeature 还会对无害特征、弹药箱返回 true，这里只算真正的"实际比看起来差"。
        /// </summary>
        public static bool WillExposeDefect(StoreClient c, GameItem it)
        {
            if (c == null || it == null) return false;
            if (ExposesDefect(c, it)) return true;
            foreach (GameItem child in Safe.Get(() => StoreClient.GetInspectableChildren(it), new List<GameItem>()))
                if (ExposesDefect(c, child)) return true;
            return false;
        }

        static bool ExposesDefect(StoreClient c, GameItem it)
        {
            if (it?.itemFeatures == null) return false;
            foreach (ItemFeature f in it.itemFeatures)
                if (ItemTruth.Hidden(f) == ItemTruth.HiddenKind.Defect && Safe.Get(() => !f.IsExposed() && c.CanClientExposeThisFeature(f))) return true;
            return false;
        }

        public struct Odds { public int Percent, Accept, Stay, Leave, BudgetCut; }

        /// <summary>加价（顾客买）或压价（顾客卖）的成功/拒绝留下/生气离开概率。</summary>
        public static List<Odds> BargainOdds(StoreClient c)
        {
            var list = new List<Odds>();
            if (c == null) return list;
            int rep = RepBonus(c.clientFaction, 6);
            int ev = string.IsNullOrEmpty(c.eventSourceId) ? 0 : 15;
            int dm = Safe.Get(() => PlayerStore.Instance.dealMakerBargainBonus);
            for (int i = 0; i < Percents.Length; i++)
            {
                int p = Percents[i];
                int acc = Mathf.RoundToInt(100f - p * 2f + rep + ev + dm);
                int stay = Mathf.RoundToInt(100f - p * 1.2f + rep + ev);
                if (c.alwaysRejectBadBargain) acc = 0;
                acc = Mathf.Clamp(acc, 0, 100); stay = Mathf.Clamp(Math.Max(stay, acc), 0, 100);
                if (c.staysAfterFailedBargain) stay = 100;
                if (c.isAug) { acc = 0; stay = 100; } // RefuseAugHaggle：改造人只拒绝，不会生气离开
                list.Add(new Odds { Percent = p, Accept = acc, Stay = stay - acc, Leave = 100 - stay, BudgetCut = BudgetCut[i] });
            }
            return list;
        }

        /// <summary>按真实身份计算的成功率；-1 = 沿用游戏的数字。</summary>
        public static int RealChance(StoreClient c, BargainType type, int percent)
        {
            if (c == null) return -1;
            switch (type)
            {
                case BargainType.Threaten: return c.isAug ? 100 : 0;
                case BargainType.Blackmail: return c.IsWanted() ? -1 : 0;
                case BargainType.Markup:
                case BargainType.BuyingDiscount: return c.isAug ? 0 : -1;
            }
            return -1;
        }

        /// <summary>写进原版讲价按钮提示的真相说明；没有需要提醒的返回 null。</summary>
        public static string TruthNote(StoreClient c, BargainType type)
        {
            if (c == null) return null;
            switch (type)
            {
                case BargainType.Threaten:
                    return c.isAug ? Loc.T("上帝视角：他确实是改造人，威胁必定成功（价格对你有利 20%）")
                                   : Loc.T("上帝视角：他不是改造人！威胁必定失败：势力声望 −7（50% 几率 −10 并当场离开）");
                case BargainType.Blackmail:
                    return c.IsWanted() ? Loc.T("上帝视角：他是通缉犯，勒索有效；失败 −5 声望")
                                        : Loc.T("上帝视角：他不是通缉犯！勒索必定失败：势力声望 −7（50% 几率 −10 并当场离开）");
                case BargainType.Markup:
                case BargainType.BuyingDiscount:
                    return c.isAug ? Loc.T("上帝视角：他是改造人，一律拒绝讲价（不会离开）") : null;
            }
            return null;
        }

        public static int BlackmailChance(StoreClient c)
        {
            if (c == null || c.isSecurity) return 0;
            if (!c.IsWanted()) return -1; // 无辜者
            int v = 60 + RepBonus(c.clientFaction, 4) + (string.IsNullOrEmpty(c.eventSourceId) ? 0 : 15) + Safe.Get(() => PlayerStore.Instance.dealMakerBargainBonus);
            if (c.alwaysRejectBadBargain) v = 0;
            return Mathf.Clamp(v, 0, 100);
        }

        public class Sellable { public GameItem Item; public long Price; public bool Affordable; public string Reason; public Locator.Place Where; }

        /// <summary>他想要、但在特殊位置的物品（垃圾桶、机器里、夜间背包……）：不计入可卖，单独列出并标明位置类型。</summary>
        public static int UnreachableWanted;
        public static List<Sellable> Special = new List<Sellable>();

        /// <summary>客人会买你哪些物品（遍历你拥有的全部物品）。</summary>
        static StoreClient cacheClient; static float cacheTime; static List<Sellable> cache;

        internal static void ClearCache()
        {
            cacheClient = null;
            cache = null;
            Special.Clear();
            UnreachableWanted = 0;
        }

        public static List<Sellable> WhatClientBuys(StoreClient c, int max = 200)
        {
            if (c == cacheClient && cache != null && Time.realtimeSinceStartup - cacheTime < 1f) return cache;
            cacheClient = c; cacheTime = Time.realtimeSinceStartup; cache = Compute(c, max);
            return cache;
        }

        static List<Sellable> Compute(StoreClient c, int max)
        {
            var res = new List<Sellable>();
            UnreachableWanted = 0;
            var special = new List<Sellable>();
            Special = special;
            if (c == null || !(c.IsClientBuying())) return res;
            // 预估把自己的货放到柜台时的零售加价。buyPriceModifier 只用于玩家买入的货。
            bool markup = c.acceptRetailMarkup && Difficulty.Rules.retailMarkup > 0;
            foreach (GameItem it in Game.OwnedItems())
            {
                if (res.Count >= max) break;
                bool buys = Safe.Get(() => c.IsClientBuyingThisItem(it, true));
                if (!buys) continue;
                // 只算能拿去卖的：主背包/柜台/展示柜（及其中的普通箱包）；垃圾桶、机器里装的零件、夜间背包等不算
                var where = Locator.Of(it);
                if (!where.Sellable)
                {
                    UnreachableWanted++;
                    if (special.Count < 50) special.Add(new Sellable { Item = it, Price = Safe.Get(() => it.GetCurrentValue(forceMarkup: markup), 0), Affordable = false, Reason = where.Why, Where = where });
                    continue;
                }
                long price = Safe.Get(() => it.GetCurrentValue(forceMarkup: markup), 0);
                bool afford = !c.useClientBudget || price <= Safe.Get(() => c.GetBudget());
                string reason = null;
                if (c.isRequireVariety && Safe.Get(() => c.IsItemInVarietyList(it))) reason = Loc.T("已买过同类（要求多样性）");
                res.Add(new Sellable { Item = it, Price = price, Affordable = afford, Reason = reason, Where = where });
            }
            res.Sort((a, b) => b.Price.CompareTo(a.Price));
            return res;
        }
    }
}
