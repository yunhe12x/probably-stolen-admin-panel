using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    public enum IssueKind { Counterfeit, Stolen, Contraband, Defect, FakeStats, Toxic, Mislabel, NotOwned, Upside, Prize }

    /// <summary>一种问题的定义：标记字、颜色，以及"怎么判定 / 有什么后果 / 该怎么办"三句话。</summary>
    public class IssueDef
    {
        public IssueKind Kind; public string ZMark, ZName; public Color Color; public bool Bad;
        public string ZHow, ZEffect, ZTodo;
        public string Mark => Loc.T(ZMark); public string Name => Loc.T(ZName);
        public string How => Loc.T(ZHow); public string Effect => Loc.T(ZEffect); public string Todo => Loc.T(ZTodo);
        public Flag Show;
        /// <summary>写进游戏原生提示框时用的调色板颜色（提示框只支持调色板）。</summary>
        public RenderHandler.ColorPalette Palette;
    }

    public class Issue
    {
        public IssueKind Kind; public string Detail;
        public IssueDef Def => Issues.Def(Kind);
    }

    /// <summary>
    /// 物品问题判定的唯一来源。格子标记、物品提示框、局势小窗、上帝视角卡片都从这里取结果，
    /// 所以同一件东西在各处显示的结论一致。判定规则见每个 IssueDef 的 How。
    /// </summary>
    public static class Issues
    {
        static IssueDef D(IssueKind k, string mark, string name, Color c, bool bad, string how, string effect, string todo, bool show = true)
            => new IssueDef { Kind = k, ZMark = mark, ZName = name, Color = c, Bad = bad, ZHow = how, ZEffect = effect, ZTodo = todo, Show = new Flag("issue_" + k, Loc.T("标记「") + name + Loc.T("」"), how, show) };

        public static readonly IssueDef[] Defs =
        {
            D(IssueKind.Counterfeit, "赝", "赝品", new Color(0.92f, 0.38f, 0.86f), true,
                "邮票/香烟/注射器的真实条件不是「正品」；或带假酒标签、假 Ribwich、伪造能量信用。",
                "实际价值远低于外表。", "买入时压价或拒收；卖出时注意会检查真伪的顾客。"),
            D(IssueKind.Stolen, "赃", "赃物", new Color(0.96f, 0.32f, 0.32f), true,
                "物品带有赃物标签（STOLEN_TAG）。热度 = 被认出的几率。",
                "安保人员到店时会检查柜台和展示柜，每件赃物按热度掷骰，被认出就拦下你、不能打发并开始盘问。放在背包、储物箱里不会被到店检查发现。",
                "安保来之前把它从柜台和展示柜拿走；或在面板里「洗白」。"),
            D(IssueKind.Contraband, "禁", "违禁品", new Color(1f, 0.5f, 0.12f), true,
                "物品是违禁品（ContrabandHelper.IsContraband），等级越高越严重。",
                "安保人员到店时，柜台或展示柜上只要有违禁品必定被发现；定期安保检查会搜查，已藏好的查不到。",
                "别放在柜台/展示柜；用能藏匿的容器装好。"),
            D(IssueKind.Defect, "瑕", "隐藏缺陷", new Color(0.96f, 0.72f, 0.28f), true,
                "物品有一项特征「实际比看起来差」且还没被揭露（如锈蚀、凹痕、过期、开箱品、纯度不足）。只看游戏标记的真假条件，讲价/零售加价这类所见即所得的修正不算。",
                "被揭露后价格按实际情况下调；卖给会检查这一项的顾客时会被当场揭穿，势力声望 −1。",
                "自己用对应工具检查后再定价；或卖给不会检查的顾客。"),
            D(IssueKind.FakeStats, "假", "数值造假", new Color(0.95f, 0.9f, 0.32f), true,
                "耐久度带有造假标签，或金属锭的标注纯度与实际纯度不同。",
                "显示值可能影响估价。", "按面板列出的实际耐久度或纯度定价。"),
            D(IssueKind.Toxic, "毒", "有毒/致命", new Color(0.55f, 0.92f, 0.3f), true,
                "化学品被判定为有毒或达到致死剂量。",
                "使用或卖给顾客会造成中毒甚至死亡。", "不要使用；谨慎出售。"),
            D(IssueKind.Mislabel, "标", "错误标签", new Color(0.5f, 0.76f, 1f), true,
                "自动售货机里的物品标签与实际不符。",
                "卖出后会累积欺诈罪。", "改正标签或取出。"),
            D(IssueKind.NotOwned, "未", "未拥有", new Color(0.85f, 0.45f, 0.45f), true,
                "放在你的背包/储物箱/展示柜里，但游戏判定它不属于你（没有拥有标记，或装它的容器不是你的）。游戏自己会给它画红框、提示框写「未拥有」。" +
                "最常见的来源：把柜台上顾客的货拖进了你自己的箱子或包里——主背包本身会拒收别人的东西，但放进背包里的容器不会被拦。",
                "它仍算顾客的：不计入柜台出售总价、不能卖、不能使用或加工；顾客离开时也不会被收走，就一直卡在你的箱子里。",
                "放回柜台还给顾客；或在局势小窗/「我的物品真相」里点「认领」直接设为你的（作弊）。"),
            D(IssueKind.Upside, "惊", "隐藏惊喜", new Color(0.3f, 0.9f, 0.78f), false,
                "物品有一项特征「实际比看起来好」且还没被揭露。",
                "揭露后价格上涨。", "买入时别声张；卖出前先检查揭露，卖更高价。"),
            D(IssueKind.Prize, "奖", "中奖", new Color(1f, 0.85f, 0.3f), false,
                "彩票已开奖且中奖，或刮刮乐的三个符号能中奖（生成时就已决定）。",
                "可以兑奖。", "彩票拿去兑奖；刮刮乐刮开即可。"),
        };

        public static IssueDef Def(IssueKind k) => Defs[(int)k];

        static Issues()
        {
            var p = new[] { RenderHandler.ColorPalette.LightPurple, RenderHandler.ColorPalette.LightRed, RenderHandler.ColorPalette.Orange, RenderHandler.ColorPalette.LightOrange,
                            RenderHandler.ColorPalette.LightYellow, RenderHandler.ColorPalette.LightGreen, RenderHandler.ColorPalette.LightBlue, RenderHandler.ColorPalette.LightRed, RenderHandler.ColorPalette.LightTurquoise, RenderHandler.ColorPalette.Yellow };
            for (int i = 0; i < Defs.Length; i++) Defs[i].Palette = p[i];
        }

        // ---------------- 判定（带缓存）----------------
        static readonly Dictionary<int, KeyValuePair<float, List<Issue>>> cache = new Dictionary<int, KeyValuePair<float, List<Issue>>>();
        static readonly List<Issue> none = new List<Issue>();

        public static List<Issue> Of(GameItem it, float maxAge = 2f)
        {
            if (it == null) return none;
            float now = Time.realtimeSinceStartup;
            if (cache.TryGetValue(it.uniqueId, out var c) && now - c.Key < maxAge) return c.Value;
            var list = Compute(it);
            cache[it.uniqueId] = new KeyValuePair<float, List<Issue>>(now, list);
            if (cache.Count > 5000) cache.Clear();
            return list;
        }

        public static bool AnyBad(GameItem it) => Of(it).Any(i => i.Def.Bad);

        public static void ClearCache() => cache.Clear();

        static readonly string[,] Genuine =
        {
            { "CATEGORY_GENUINE_STAMP", "genuineStamp", Loc.T("邮票") },
            { "CATEGORY_GENUINE_CIGARETTE", "genuineCigarette", Loc.T("香烟") },
            { "CATEGORY_GENUINE_INJECTOR", "genuineInjector", Loc.T("注射器") },
        };

        static List<Issue> Compute(GameItem it)
        {
            var L = new List<Issue>();
            void Add(IssueKind k, string d) => L.Add(new Issue { Kind = k, Detail = d });

            // 赝品
            for (int i = 0; i < Genuine.GetLength(0); i++)
            {
                string cat = Genuine[i, 0], ok = Genuine[i, 1], name = Genuine[i, 2];
                ItemFeature f = Safe.Get(() => it.FindItemFeatureByCategory(cat));
                if (f?.realCondition == null || f.realCondition.identifier == ok) continue;
                string what = Ui.StripTags(f.realCondition.display ?? f.realCondition.identifier);
                Add(IssueKind.Counterfeit, Loc.T("假") + name + Loc.T("（") + what + Loc.T("）") + (Safe.Get(() => f.IsExposed()) ? Loc.T("，已被揭穿") : Loc.T("，还没被发现")));
            }
            if (Safe.Get(() => it.IsTag("WINE_COUNTERFEIT_TAG"))) Add(IssueKind.Counterfeit, Loc.T("假酒"));
            if (Safe.Get(() => RibwichHelper.IsCounterfeit(it))) Add(IssueKind.Counterfeit, Loc.T("假 Ribwich"));
            if (it.identifier == "energy_credit_counterfeit") Add(IssueKind.Counterfeit, Loc.T("伪造的能量信用"));

            // 赃物 / 违禁
            if (Safe.Get(() => StolenHelper.IsStolenItem(it)))
            {
                int heat = Math.Min(100, Safe.Get(() => StolenHelper.GetFoundChance(it)));
                Add(IssueKind.Stolen, Loc.T("热度 ") + heat + Loc.T("%：放在柜台/展示柜时，安保到店有 ") + heat + Loc.T("% 几率认出"));
            }
            if (Safe.Get(() => ContrabandHelper.IsContraband(it)))
            {
                int lv = Safe.Get(() => ContrabandHelper.GetContrabandLevelInInt(it));
                bool serious = Safe.Get(() => ContrabandHelper.IsSeriousContraband(it));
                bool hidden = Safe.Get(() => ContrabandHelper.IsConcealedFromInspection(it));
                Add(IssueKind.Contraband, (serious ? Loc.T("严重违禁") : Loc.T("违禁")) + Loc.T("（等级 ") + lv + Loc.T("）") + (hidden ? Loc.T("，已藏好，定期检查查不到") : Loc.T("，没有藏匿")));
            }

            // 隐藏特征
            if (it.itemFeatures != null)
                foreach (ItemFeature f in it.itemFeatures)
                {
                    if (f == null) continue;
                    string cat = Safe.Get(() => f.GetCategory(), "");
                    if (cat.StartsWith("CATEGORY_GENUINE_")) continue; // 真伪类已在「赝品」里
                    var h = ItemTruth.Hidden(f);
                    if (h == ItemTruth.HiddenKind.None) continue;
                    Add(h == ItemTruth.HiddenKind.Defect ? IssueKind.Defect : IssueKind.Upside, ItemTruth.DescribeHidden(f, cat));
                }

            // 数值造假
            if (Safe.Get(() => it.IsTag("DURABILITY_FAKE_TAG")))
                Add(IssueKind.FakeStats, Loc.T("耐久度显示 ") + Safe.Get(() => DurabilityHelper.GetFakeDisplayString(it)) + Loc.T("，实际 ") + Safe.Get(() => DurabilityHelper.GetRealDisplayString(it)));
            if (Safe.Get(() => it.IsTag(IngotPurityHelper.INGOT_PURITY_TAG) && it.IsTag(IngotPurityHelper.INGOT_PURITY_FAKE_TAG)))
            {
                string shown = Safe.Get(() => IngotPurityHelper.GetFakePurity(it));
                string actual = Safe.Get(() => IngotPurityHelper.GetPurity(it));
                if (shown != actual && !string.IsNullOrEmpty(shown) && !string.IsNullOrEmpty(actual) &&
                    IngotPurityHelper.ingotPurities.TryGetValue(shown, out var shownPurity) &&
                    IngotPurityHelper.ingotPurities.TryGetValue(actual, out var actualPurity))
                    Add(IssueKind.FakeStats, Loc.T("纯度显示 ") + Ui.StripTags(shownPurity.itemCondition.display) +
                        Loc.T("，实际 ") + Ui.StripTags(actualPurity.itemCondition.display));
            }

            // 毒 / 错标
            if (Safe.Get(() => ChemicalFeedbackHelper.IsLethal(it))) Add(IssueKind.Toxic, Loc.T("致命，致死剂量 ") + Safe.Get(() => ChemicalFeedbackHelper.GetLethalDose(it)));
            else if (Safe.Get(() => ChemicalFeedbackHelper.IsToxic(it))) Add(IssueKind.Toxic, Loc.T("有毒"));
            if (Safe.Get(() => VendingMachineHelper.IsMislabelled(it))) Add(IssueKind.Mislabel, Loc.T("标签与实物不符"));

            // 未拥有（只看你的存放区；柜台上顾客的货本来就不是你的）
            if (!Safe.Get(() => GeneralHelper.IsItemEffectivelyOwned(it), true) && Game.InStorage(it))
                Add(IssueKind.NotOwned, Safe.Get(() => GeneralHelper.IsItemOwned(it)) ? Loc.T("装它的容器不是你的") : Loc.T("这件物品不是你的"));

            // 中奖
            if (Safe.Get(() => it.IsTag("LOTTERY_TICKET_TAG")))
            {
                string win = Safe.Get(() => it.GetTagReadonly("LOTTERY_WINNING_NUMBER_TAG").GetString());
                if (!string.IsNullOrEmpty(win))
                {
                    int m = Safe.Get(() => LotteryHelper.CountMatches(it, win));
                    long prize = Safe.Get(() => (long)LotteryHelper.GetPrizeForMatches(m));
                    if (prize > 0) Add(IssueKind.Prize, Loc.T("彩票中 ") + m + Loc.T(" 个号码，奖金 ") + prize);
                }
            }
            if (Safe.Get(() => it.IsTag("SCRATCHER_TAG")))
            {
                var syms = new List<int>();
                for (int i = 1; i <= 3; i++) { int k = i; syms.Add(Safe.Get(() => it.GetTagReadonly("SCRATCHER_SYMBOL" + k).GetInt())); }
                int p = ItemTruth.ScratchPrize(syms);
                if (p > 0) Add(IssueKind.Prize, Loc.T("刮刮乐全刮开可得 ") + p);
            }
            return L;
        }

        /// <summary>同一种问题只取第一条，按定义顺序（严重的在前）。</summary>
        public static List<IssueKind> Kinds(IEnumerable<Issue> list) => list.Select(i => i.Kind).Distinct().OrderBy(k => (int)k).ToList();

        public static string Summary(GameItem it, bool includeGood = true)
        {
            var ks = Kinds(Of(it)).Where(k => includeGood || Def(k).Bad).ToList();
            return ks.Count == 0 ? null : string.Join(" ", ks.Select(k => Ui.Col("[" + Def(k).Mark + "]" + Def(k).Name, Def(k).Color)));
        }
    }
}
