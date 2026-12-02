using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    // ============================ 总览 ============================
    public static class TabOverview
    {
        public static void Draw()
        {
            PlayerStore p = PlayerStore.Instance; StoreStation st = StoreStation.Instance;
            Ui.H1(Loc.T("总览"));
            Ui.BeginSection(Loc.T("当前局面"));
            Ui.InfoRow(Loc.T("店铺 / 玩家"), p.storeName + " / " + p.playerName);
            Ui.InfoRow(Loc.T("游戏天数"), Loc.T("第 ") + st.dayCounter + Loc.T(" 天   营业状态：") + (p.storeState == PlayerStore.StoreState.OPEN ? Loc.T("营业中") : p.storeState == PlayerStore.StoreState.MORNING ? Loc.T("早晨") : Loc.T("已关门")));
            Ui.InfoRow(Loc.T("难度"), Safe.Get(() => Difficulty.Current.GetTitle(), p.difficultyId) + Loc.T("（") + p.difficultyId + Loc.T("）  开局：") + p.startType + " " + p.startScenarioId);
            Ui.InfoRow(Loc.T("资金 / 人情点"), p.playerCash.ToString("N0") + " / " + p.wildFavor);
            Ui.InfoRow(Loc.T("房租"), p.GetRentValue() + Loc.T("，") + p.dayUntilRent + Loc.T(" 天后到期") + (p.loanValue > 0 ? Loc.T("    贷款 ") + p.loanValue + Loc.T("，") + p.dayUntilLoan + Loc.T(" 天后到期") : ""), Loc.T("房东到期会上门收租，交不起会触发惩罚/宽限。"));
            Ui.InfoRow(Loc.T("安保证据"), p.secData.evidenceLevel + "%  " + Safe.Get(() => p.secData.GetEvidenceLevelDisplay()) + Loc.T("  预计判决：") + Ui.StripTags(Safe.Get(() => p.secData.GetProjectedSentence(), "-")), Loc.T("证据越高越接近被派警官/判刑。在「安保」页可清零。"), p.secData.evidenceLevel > 60 ? Ui.ValueBad : null);
            Ui.InfoRow(Loc.T("下次安保检查"), p.storeClientManager.dayUntilInspection + Loc.T(" 天后"));
            Ui.InfoRow(Loc.T("今日待客"), Game.Queue.Count + Loc.T(" 人") + (Game.CurrentClient != null ? Loc.T("，当前：") + Game.CurrentClient.displayName : ""));
            Ui.InfoRow(Loc.T("活跃事件"), string.Join(Loc.T("、"), st.storeEventManager.GetActiveEvents().Select(e => Ui.StripTags(e.GetDisplayName()) + "(" + e.duration + Loc.T("天)"))));
            Ui.EndSection();

            Ui.BeginSection(Loc.T("一键操作"), Loc.T("常用功能的快捷按钮；更细的调整在左侧各分页。"));
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("+1,000 资金"), Loc.T("立即增加 1000 信用点。"))) p.ModCash(1000);
            if (Ui.Btn(Loc.T("+10,000 资金"), Loc.T("立即增加 10000 信用点。"))) p.ModCash(10000);
            if (Ui.Btn(Loc.T("+500 人情点"), Loc.T("增加地下网络人情点，用于购买网络升级。"))) p.wildFavor += 500;
            if (Ui.Btn(Loc.T("证据清零"), Loc.T("安保证据等级设为 0（罪行记录保留，可在安保页清空）。"))) p.secData.evidenceLevel = 0;
            if (Ui.Btn(Loc.T("声望全满"), Loc.T("所有势力声望 +400（会被各势力上限截断），解锁所有正面势力特性。"), Ui.ButtonPrimary)) { foreach (var r in p.storeReputations) r.ModReputation(400); StoreReputation.UpdateReputation(); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("开门营业"), Loc.T("强制打开卷帘门（开始营业，顾客开始进店）。"))) Safe.Run(Loc.T("开门"), () => StoreShutterButton.Instance.OpenShutter());
            if (Ui.Btn(Loc.T("关门打烊"), Loc.T("强制关闭卷帘门（结束当天营业）。"))) Safe.Run(Loc.T("关门"), () => StoreShutterButton.Instance.CloseShutter());
            if (Ui.Btn(Loc.T("跳过下一位顾客"), Loc.T("把队列中的下一位顾客移除（他今天不会来了）。"))) Safe.Run(Loc.T("跳过"), () => { if (Game.Queue.Count > 0) { Game.Queue.RemoveAt(0); p.LogQueuedClient(); } });
            if (Ui.Btn(Loc.T("清空垃圾桶"), Loc.T("永久清除垃圾桶里的物品。"))) Safe.Run(Loc.T("清垃圾"), () => p.ClearTrash());
            if (Ui.Btn(Loc.T("机器夜间结算一次"), Loc.T("立即让所有机器执行一次'夜间循环'（种植生长、酿造、生产等推进一晚）。"))) Safe.Run(Loc.T("机器"), DebugPanel.SkipNightMachine);
            if (Ui.Btn(Loc.T("打开物品生成器"), Loc.T("跳到「物资」页。"))) AdminHost.GoTo(3);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Ui.EndSection();

            // 顾客详情在「上帝视角」「交易助手」和常驻小窗里都有，这里只给一行入口
            StoreClient c = Game.CurrentClient;
            GUILayout.BeginHorizontal(Ui.Panel);
            GUILayout.Label(c == null ? Ui.Col(Loc.T("现在没有顾客在柜台前。"), Ui.Dim) : Loc.T("当前顾客：") + Ui.B(c.displayName ?? c.identifier) + "  " + Game.IntentName(c.clientIntent)
                + (c.isWanted ? Ui.Col(Loc.T("  [通缉]"), Ui.Bad) : "") + (c.isAug ? Ui.Col(Loc.T("  [改造人]"), Ui.Bad) : "") + (c.isSecurity ? Ui.Col(Loc.T("  [安保]"), Ui.Warn) : ""), Ui.Value);
            GUILayout.FlexibleSpace();
            if (c != null && Ui.Btn(Loc.T("交易助手"), Loc.T("他会买什么、讲价成功率。"), Ui.ButtonSmall)) AdminHost.GoTo(2);
            if (Ui.Btn(Loc.T("顾客队列"), Loc.T("上帝视角：当前与排队顾客的全部隐藏信息。"), Ui.ButtonSmall)) AdminHost.GoTo(1);
            GUILayout.EndHorizontal();
            Ui.Note(Loc.T("屏幕角落的「局势提示」小窗（") + StatusHud.Key + Loc.T("）会一直显示顾客身份、柜台问题货与讲价成功率；背包里的物品会按顾客需求自动加彩色框。"));
        }
    }

    // ============================ 上帝视角 ============================
    public static class TabGodView
    {
        public static int Sub;
        static bool onlyDanger = true;
        static string ownedFilter = "";
        static int page;
        static List<GameItem> ownedCache; static string ownedSig; static float ownedTime;

        public static void Draw()
        {
            Ui.H1(Loc.T("上帝视角"));
            Sub = Ui.Tabs(Sub, new[] { Loc.T("顾客队列"), Loc.T("柜台物品真相"), Loc.T("我的物品真相"), Loc.T("未来日程"), Loc.T("彩票与刮刮乐"), Loc.T("图例与判定规则") });
            Ui.Sep();
            switch (Sub)
            {
                case 0: Queue(); break;
                case 1: Counter(); break;
                case 2: Owned(); break;
                case 3: Future(); break;
                case 4: Lottery(); break;
                case 5: Legend(); break;
            }
        }

        static void Queue()
        {
            PlayerStore p = PlayerStore.Instance;
            Ui.Para(Loc.T("今天接下来按顺序会来的顾客（#1 = 下一位）。顾客要卖的货物在他打招呼结束时才随机生成，所以这里能看到身份/预算/偏好，但看不到尚未生成的货物；货物上柜台后请看「柜台物品真相」。"));
            StoreClient cur = Game.CurrentClient;
            if (cur != null)
            {
                Ui.H2(Loc.T("▶ 正在柜台的顾客"));
                Widgets.ClientCard(cur, -1, () =>
                {
                    GUILayout.BeginHorizontal();
                    if (Ui.Btn(Loc.T("预算+1000"), Loc.T("给当前顾客预算增加 1000。"), Ui.ButtonSmall)) cur.ModBudget(1000);
                    if (Ui.Btn(Loc.T("预算无限"), Loc.T("预算设为 999999。"), Ui.ButtonSmall)) cur.OverrideBudget(999999);
                    if (Ui.Btn(Loc.T("交易助手"), Loc.T("查看他会买你哪些东西、讲价成功率。"), Ui.ButtonSmall)) AdminHost.GoTo(2);
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                });
            }
            RecentVisitors();
            var q = Game.Queue;
            Ui.H2(Loc.T("排队中（") + q.Count + Loc.T(" 人）"));
            if (q.Count == 0) Ui.Note(Loc.T("队列为空。新的一天开始时（开门前）会生成当天的顾客。"));
            for (int i = 0; i < q.Count; i++)
            {
                StoreClient c = q[i]; int idx = i;
                Widgets.ClientCard(c, i, () =>
                {
                    GUILayout.BeginHorizontal();
                    if (idx > 0 && Ui.Btn(Loc.T("提到最前"), Loc.T("让他成为下一位进店的顾客。"), Ui.ButtonSmall)) { q.RemoveAt(idx); q.Insert(0, c); }
                    if (idx < q.Count - 1 && Ui.Btn(Loc.T("往后排"), Loc.T("与后一位交换顺序。"), Ui.ButtonSmall)) { q.RemoveAt(idx); q.Insert(idx + 1, c); }
                    if (Ui.Btn(Loc.T("移出队列"), Loc.T("他今天不会来了。"), Ui.ButtonDanger)) { q.RemoveAt(idx); p.LogQueuedClient(); }
                    if (c.useClientBudget && Ui.Btn(Loc.T("预算+1000"), Loc.T("提前给他加预算。"), Ui.ButtonSmall)) c.ModBudget(1000);
                    if (c.IsClientBuying() && Ui.Btn(Loc.T("他会买我什么?"), Loc.T("列出他会买的、你拥有的物品与估价。"), Ui.ButtonSmall)) { TabTrade.Focus = c; AdminHost.GoTo(2); }
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                });
            }
        }

        static void Legend()
        {
            Ui.Para(Loc.T("格子上有两类标记：")+Ui.B(Loc.T("四角的彩色角标"))+Loc.T("表示它和当前顾客或你悬停物品的关系；")+Ui.B(Loc.T("左上角带字的小方块"))+Loc.T("表示这件东西本身的问题，一种问题一个，最严重的排最左。物品卡片、游戏提示框和局势小窗里写的问题，都来自下面同一套规则。"));
            Ui.BeginSection(Loc.T("角标（关系）"));
            Ui.InfoRow(Ui.Col(Loc.T("绿"), Highlighter.Want), Loc.T("当前顾客想买，并且买得起"));
            Ui.InfoRow(Ui.Col(Loc.T("黄"), Highlighter.WantBlocked), Loc.T("他想买，但超预算，或同类已买过（要求多样性的顾客）"));
            Ui.InfoRow(Ui.Col(Loc.T("橙"), Highlighter.Scam), Loc.T("他想买，但他会当场揭穿这件货的隐藏缺陷（−1 声望，按实际价格成交）"));
            Ui.InfoRow(Ui.Col(Loc.T("青（呼吸）"), Highlighter.RelTool), Loc.T("悬停物品的工具关系：能用在它身上的钥匙卡/工具/维修材料，或它能作用的物品"));
            Ui.InfoRow(Ui.Col(Loc.T("紫（呼吸）"), Highlighter.RelRecipe), Loc.T("悬停物品的配方/投料关系：它的原料、能加工它的机器，或能把它投进去的机器（如废料→熔炉、粪便→焚化炉）"));
            Ui.InfoRow(Ui.Col(Loc.T("白（呼吸）"), Highlighter.RelSame), Loc.T("与悬停物品同种"));
            Ui.EndSection();
            Ui.BeginSection(Loc.T("问题标记（物品本身）"));
            Widgets.IssueLegend(false);
            Ui.EndSection();
        }

        static bool restoreBudget;

        /// <summary>今天离开的顾客：一键叫回（原样，带回他的货）或叫一位同类新顾客。</summary>
        public static void RecentVisitors()
        {
            var list = Recall.History;
            Ui.H2(Loc.T("今天刚离开的顾客（") + list.Count + Loc.T("）"));
            string why = Recall.CanRecall();
            GUILayout.BeginHorizontal();
            Recall.KeepGoods.Set(Ui.Toggle(Recall.KeepGoods, Recall.KeepGoods.Label, Recall.KeepGoods.Hint));
            restoreBudget = Ui.Toggle(restoreBudget, Loc.T("叫回时恢复进店时的预算"), Loc.T("勾选后叫回的顾客预算恢复到他刚进店时的数额；不勾选则保留他离开时剩下的预算。"));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (list.Count == 0) { Ui.Note(Loc.T("还没有顾客离开。开门营业后，每位离开的顾客都会记在这里（只保留当天）。")); return; }
            if (why != null) Ui.Note(Ui.Col(Loc.T("现在不能叫人：") + why, Ui.Warn));
            foreach (var v in list.Take(8))
            {
                GUILayout.BeginHorizontal(Ui.Panel);
                Ui.DrawSprite(Widgets.ClientSprite(v.Client), 32, 32);
                string info = Ui.B(v.Name) + "  " + Ui.Col(Game.IntentName(v.ArrivalIntent), Ui.Accent)
                    + (v.UsesBudget ? Loc.T("  预算 ") + v.LeftBudget.ToString("N0") + Ui.Col(Loc.T("（进店时 ") + v.ArrivalBudget.ToString("N0") + Loc.T("）"), Ui.Dim) : "")
                    + (v.GoodsCount > 0 ? "  " + Ui.Col(Loc.T("暂存货物 ") + v.GoodsCount + Loc.T(" 件"), Ui.Info) : "")
                    + (v.LeftAngry ? "  " + Ui.Col(Loc.T("生气离开"), Ui.Bad) : "")
                    + (Game.Queue.Contains(v.Client) || Game.CurrentClient == v.Client ? "  " + Ui.Col(Loc.T("已叫回"), Ui.Good) : "");
                GUILayout.Label(info, Ui.Value);
                GUILayout.FlexibleSpace();
                GUI.enabled = why == null && Game.CurrentClient != v.Client;
                var vv = v;
                if (Ui.Btn(Loc.T("叫回来"), Loc.T("让这位顾客马上回到柜台（同一个人、他的身份和货都不变）。柜台前有人时，他会排在下一位。"), Ui.ButtonPrimary)) Safe.Run(Loc.T("叫回"), () => Recall.Bring(vv, restoreBudget));
                if (Ui.Btn(Loc.T("来个同类新顾客"), Loc.T("按同一顾客类型重新生成一位：新的预算、新的货。剧情/特殊顾客可能没有可用的生成方法。"), Ui.ButtonSmall))
                    Safe.Run(Loc.T("同类新顾客"), () => { if (!Recall.BringFresh(vv.Id)) Log.Add(Loc.T("这类顾客没有可用的生成方法：") + vv.Id); });
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        static void Counter()
        {
            // 按"谁的货"分组比按前/后柜台更有用：顾客的货看真伪，你的货看会不会被他识破
            var all = Game.CounterItems(true).Concat(Game.CounterItems(false)).ToList();
            var theirs = all.Where(i => !GeneralHelper.IsItemOwned(i)).OrderByDescending(Highlighter.IsDanger).ToList();
            var mine = all.Where(i => GeneralHelper.IsItemOwned(i)).ToList();
            StoreClient c = Game.CurrentClient;
            Ui.H2(Loc.T("顾客的货（") + theirs.Count + Loc.T(" 件，有问题的排在前面）"));
            if (theirs.Count == 0) Ui.Note(Loc.T("空"));
            foreach (var it in theirs) Widgets.ItemCard(it);
            Ui.H2(Loc.T("你放上柜台的货（") + mine.Count + Loc.T(" 件）"));
            if (mine.Count == 0) Ui.Note(Loc.T("空"));
            foreach (var it in mine)
            {
                bool exposed = c != null && Safe.Get(() => Trade.WillExposeDefect(c, it));
                Widgets.ItemCard(it, true, exposed ? Ui.Col(Loc.T("⚠ 当前顾客会识破它的隐藏缺陷"), Highlighter.Scam) : null);
            }
        }

        static void Owned()
        {
            Ui.Para(Loc.T("扫描你拥有的所有物品（含背包、储物、机器内）。默认只显示'有问题'的：赝品、赃物、违禁、未揭露的负面特征、有毒等。"));
            var unowned = Game.UnownedInStorage();
            if (unowned.Count > 0)
            {
                var d = Issues.Def(IssueKind.NotOwned);
                GUILayout.BeginHorizontal(Ui.Panel);
                GUILayout.Label(Ui.Col("[" + d.Mark + "]", d.Color) + Loc.T(" 你的箱子里有 ") + Ui.Col(unowned.Count.ToString(), Ui.Bad) + Loc.T(" 件东西不属于你：") + string.Join(Loc.T("、"), unowned.Take(6).Select(i => i.name)) + (unowned.Count > 6 ? "…" : ""), Ui.Value);
                GUILayout.FlexibleSpace();
                if (Ui.Btn(Loc.T("全部认领"), d.How + "\n" + d.Effect + Loc.T("\n点这里把它们（连同里面装的东西）设为你的。"), Ui.ButtonSmall)) Safe.Run(Loc.T("认领"), () => Game.ClaimUnowned());
                GUILayout.EndHorizontal();
                foreach (var it in unowned.Take(15)) Widgets.ItemCard(it);
            }
            GUILayout.BeginHorizontal();
            onlyDanger = Ui.Toggle(onlyDanger, Loc.T("只显示有问题的物品"), Loc.T("关闭后显示全部物品。"));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            ownedFilter = Widgets.Search("owned_filter", ownedFilter, Loc.T("按名称或 ID 过滤"));
            // 全量扫描较重，1.5 秒或条件变化时才重新计算
            string sig = ownedFilter + "|" + onlyDanger;
            if (ownedCache == null || sig != ownedSig || Time.realtimeSinceStartup - ownedTime > 1.5f)
            {
                var all = Game.OwnedItems().Where(i => i != null).ToList();
                if (!string.IsNullOrEmpty(ownedFilter)) { string f = ownedFilter.ToLowerInvariant(); all = all.Where(i => (i.name + " " + i.identifier).ToLowerInvariant().Contains(f)).ToList(); }
                if (onlyDanger) all = all.Where(Issues.AnyBad).ToList();
                ownedCache = all; ownedSig = sig; ownedTime = Time.realtimeSinceStartup;
            }
            var items = ownedCache;
            Widgets.Pager(ref page, items.Count, 15);
            foreach (var it in items.Skip(page * 15).Take(15)) Widgets.ItemCard(it);
        }

        static void Future()
        {
            PlayerStore p = PlayerStore.Instance; StoreStation st = StoreStation.Instance; StoreEventManager em = st.storeEventManager; int day = st.dayCounter;
            Ui.BeginSection(Loc.T("倒计时"));
            Ui.InfoRow(Loc.T("交房租"), p.dayUntilRent + Loc.T(" 天后（第 ") + (day + p.dayUntilRent) + Loc.T(" 天），金额 ") + p.GetRentValue());
            if (p.loanValue > 0) Ui.InfoRow(Loc.T("还贷款"), p.dayUntilLoan + Loc.T(" 天后，金额 ") + p.loanValue);
            Ui.InfoRow(Loc.T("安保检查"), p.storeClientManager.dayUntilInspection + Loc.T(" 天后") + (Safe.Get(() => p.storeClientManager.IsInspectionCountdownActive()) ? "" : Loc.T("（倒计时未激活）")));
            if (p.isAugIntroduced && !p.isAugEnded) Ui.InfoRow(Loc.T("改造人"), Loc.T("下次出现：第 ") + p.nextAugSpawnDay + Loc.T(" 天   威胁度 ") + p.augPresence + "/100");
            int dw = p.storeClientManager.daySinceWantedWasQueued;
            Ui.InfoRow(Loc.T("通缉犯"), Loc.T("距上次 ") + dw + Loc.T(" 天，下一天出现几率约 ") + Math.Min(100, 4 + 2 * (dw + 1)) + Loc.T("%（满 16 天必出）"), Loc.T("原版公式：基础 4% + 每天 2%，16 天保底。"));
            Ui.EndSection();

            Ui.BeginSection(Loc.T("将来会来的剧情/预约顾客"));
            var ids = p.futurStoreClientIdQueue; var days = p.futurStoreClientDayQueue;
            if (ids == null || ids.Count == 0) Ui.Note(Loc.T("无"));
            else for (int i = 0; i < ids.Count; i++)
                    Ui.InfoRow(Loc.T("第 ") + (days != null && i < days.Count ? days[i].ToString() : "?") + Loc.T(" 天"), Safe.Get(() => StoreClientListDict.GetClientDisplayName(ids[i]), ids[i]) + "  [" + ids[i] + "]");
            Ui.EndSection();

            Ui.BeginSection(Loc.T("已排期的未来事件"));
            if (em.futurEvents == null || em.futurEvents.Count == 0) Ui.Note(Loc.T("无"));
            else for (int i = 0; i < em.futurEvents.Count; i++)
                {
                    StoreEvent e = em.futurEvents[i];
                    Ui.InfoRow(Loc.T("第 ") + (i < em.futurEventsDay.Count ? em.futurEventsDay[i].ToString() : "?") + Loc.T(" 天"), Ui.StripTags(e.GetDisplayName()) + " [" + e.identifier + Loc.T("] 持续 ") + e.duration + Loc.T(" 天") + (e.IsKnown ? "" : Ui.Col(Loc.T("（玩家未知）"), Ui.Warn)), Ui.StripTags(e.newsDescription));
                }
            Ui.EndSection();

            Ui.BeginSection(Loc.T("正在进行的事件"));
            foreach (var e in em.GetActiveEvents())
                Ui.InfoRow(Ui.StripTags(e.GetDisplayName()), Loc.T("剩 ") + e.duration + Loc.T(" 天  ") + Ui.StripTags(Safe.Get(() => e.GetEventPriceEffect())) + (e.isHidden ? Ui.Col(Loc.T(" (隐藏事件)"), Ui.Warn) : ""), Ui.StripTags(e.newsDescription));
            Ui.EndSection();

            Ui.BeginSection(Loc.T("事件冷却中（这些事件暂时不会出现）"));
            if (em.eventTracker.Count == 0) Ui.Note(Loc.T("无"));
            foreach (var kv in em.eventTracker)
            {
                string name = EventCatalog.All?.FirstOrDefault(x => x.Id == kv.Key)?.Name;
                Ui.InfoRow(name != null ? Ui.StripTags(name) : kv.Key, kv.Value + Loc.T(" 天"));
            }
            Ui.EndSection();

            Ui.BeginSection(Loc.T("夜间地点事件"));
            foreach (var d in Safe.Get(() => AfterhourEvents.GetAll(), new List<AfterhourEventDefinition>()))
                if (Safe.Get(() => AfterhourEvents.IsActive(d.id))) Ui.InfoRow(d.id, Loc.T("进行中，剩 ") + AfterhourEvents.GetDaysLeft(d.id) + Loc.T(" 天"));
            Ui.EndSection();
        }

        static void Lottery()
        {
            PlayerStore p = PlayerStore.Instance;
            Ui.BeginSection(Loc.T("彩票"), Loc.T("开奖在开奖日夜间进行：那一刻才从 1–49 里随机抽 6 个号（无固定种子），所以没法提前预测，只能用下面的操纵功能指定结果。幸运值会额外多抽几次，取对你持有的票最有利的一组。奖金：中 2 个 35 / 3 个 300 / 4 个 2500 / 5 个 100000 / 6 个 1000000。"));
            Ui.InfoRow(Loc.T("当前期号 / 上期号码"), p.currentLotteryEdition + " / " + (string.IsNullOrEmpty(p.currentWinningLotteryNumber) ? "—" : p.currentWinningLotteryNumber));
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("下次开奖操纵："), Ui.Label, GUILayout.Width(Ui.LabelWidth));
            int m = Ui.Choice(Cheats.LotteryRigMode, new[] { Loc.T("不操纵"), Loc.T("开出我持有的第一张票（头奖 100 万）"), Loc.T("开出指定号码") }, 3, Ui.Button);
            if (m != Cheats.LotteryRigMode) { Cheats.LotteryRigMode = m; Cheats.SaveNumbers(); Log.Add(Loc.T("彩票操纵模式 = ") + m); }
            GUILayout.EndHorizontal();
            if (Cheats.LotteryRigMode == 2) Ui.StringRow(Loc.T("指定号码"), Cheats.LotteryRigNumber, v => { Cheats.LotteryRigNumber = v; Cheats.SaveNumbers(); }, new Doc { Title = Loc.T("指定开奖号码"), Desc = Loc.T("6 个数字，空格分隔。") });
            var tickets = Game.OwnedItems().Where(i => Safe.Get(() => i.IsTag("LOTTERY_TICKET_TAG"))).ToList();
            Ui.H2(Loc.T("我持有的彩票（") + tickets.Count + Loc.T("）"));
            foreach (var t in tickets) Widgets.ItemCard(t, false);
            if (Ui.Btn(Loc.T("立即测试开奖（调试）"), Loc.T("调用游戏自带的调试开奖：生成一张必中彩票并对本期所有票开奖。"))) Safe.Run(Loc.T("测试开奖"), LotteryHelper.OnDrawWiningNumberDebug);
            Ui.EndSection();

            Ui.BeginSection(Loc.T("刮刮乐"), Loc.T("刮刮乐在生成时就决定了三个符号。★特殊符号=1：3 个 ★ 得 350，3 个相同其它得 75，2 个 ★ 得 30，2 个相同得 10。"));
            GUILayout.BeginHorizontal();
            Cheats.ScratchJackpot.Set(Ui.Toggle(Cheats.ScratchJackpot, Cheats.ScratchJackpot.Label, Cheats.ScratchJackpot.Hint));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            foreach (var t in Game.OwnedItems().Where(i => Safe.Get(() => i.IsTag("SCRATCHER_TAG")))) Widgets.ItemCard(t, false);
            Ui.EndSection();
        }
    }

    // ============================ 交易助手 ============================
    public static class TabTrade
    {
        public static StoreClient Focus;
        public static void Draw()
        {
            Ui.H1(Loc.T("交易助手"));
            StoreClient c = Focus ?? Game.CurrentClient;
            if (Focus != null && !Game.Queue.Contains(Focus) && Focus != Game.CurrentClient) { Focus = null; c = Game.CurrentClient; }
            if (Focus != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(Ui.Col(Loc.T("正在预览排队顾客（尚未进店）"), Ui.Info), Ui.Value);
                if (Ui.Btn(Loc.T("切回当前顾客"), null, Ui.ButtonSmall)) Focus = null;
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            if (c == null) { Ui.Para(Loc.T("现在没有顾客。你可以在「上帝视角→顾客队列」里点某位排队顾客的「他会买我什么?」预先查看。")); return; }
            Widgets.ClientCard(c, -1);

            // ---- 讲价成功率 ----
            Ui.BeginSection(Loc.T("讲价 / 勒索成功率（游戏真实公式）"),
                Loc.T("加价（顾客买）与压价（顾客卖）成功率 = 100 − 2×幅度% + 势力声望/6（负声望×2）+ 事件顾客 15 + 交易机加成。失败时：若随机数 < 100 − 1.2×幅度% + 声望修正 则只是拒绝，否则顾客生气离开并 −3 声望。"));
            var odds = Trade.BargainOdds(c);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("幅度"), Ui.LabelDim, GUILayout.Width(80)); GUILayout.Label(Loc.T("成功"), Ui.LabelDim, GUILayout.Width(90)); GUILayout.Label(Loc.T("被拒但留下"), Ui.LabelDim, GUILayout.Width(110)); GUILayout.Label(Loc.T("生气离开"), Ui.LabelDim, GUILayout.Width(90)); GUILayout.Label(Loc.T("成功后预算削减"), Ui.LabelDim);
            GUILayout.EndHorizontal();
            foreach (var o in odds)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(o.Percent + "%", Ui.Value, GUILayout.Width(80));
                GUILayout.Label(Ui.Col(o.Accept + "%", o.Accept >= 70 ? Ui.Good : o.Accept >= 40 ? Ui.Warn : Ui.Bad), Ui.Value, GUILayout.Width(90));
                GUILayout.Label(o.Stay + "%", Ui.Value, GUILayout.Width(110));
                GUILayout.Label(Ui.Col(o.Leave + "%", o.Leave > 0 ? Ui.Bad : Ui.Dim), Ui.Value, GUILayout.Width(90));
                GUILayout.Label(c.IsClientBuying() ? "−" + o.BudgetCut + "%" : "—", Ui.Value);
                GUILayout.EndHorizontal();
            }
            if (c.isAug) Ui.Note(Ui.Col(Loc.T("改造人拒绝任何讲价。"), Ui.Bad));
            int bm = Trade.BlackmailChance(c);
            Ui.InfoRow(Loc.T("勒索（±20%）"), bm < 0 ? Ui.Col(Loc.T("他不是罪犯：勒索无辜者会被拒绝、−7 声望，且 50% 几率离开 −10 声望"), Ui.Bad) : bm + Loc.T("% 成功（失败 −5 声望）"), Loc.T("勒索只对通缉犯（罪犯）有效：成功率 = 60 + 声望/4（负声望×2）+ 事件 15 + 交易机加成。"));
            Ui.InfoRow(Loc.T("威胁改造人（±20%）"), c.isAug ? Ui.Col(Loc.T("他是改造人：必定成功"), Ui.Good) : Ui.Col(Loc.T("他不是改造人：必定失败，−7 声望（50% 几率 −10 并离开）"), Ui.Bad),
                Loc.T("原版按钮永远显示 100%，但只有对方真是改造人才会成功。开启「讲价面板显示真实成功率」后，游戏面板上的数字也会改成真实值。"));
            Ui.InfoRow(Loc.T("让价（给折扣）"), Loc.T("必定接受；顾客预算会增加 折扣%×2（例如让 10% → 预算 +20%）"), Loc.T("给顾客打折总会成功，并提高他的预算，适合用来卖贵重物品。"));
            GUILayout.BeginHorizontal();
            Cheats.AlwaysBargain.Set(Ui.Toggle(Cheats.AlwaysBargain, Cheats.AlwaysBargain.Label, Cheats.AlwaysBargain.Hint));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Ui.EndSection();

            // ---- 他会买什么 ----
            if (c.IsClientBuying())
            {
                var list = Trade.WhatClientBuys(c);
                int budget = c.useClientBudget ? Safe.Get(() => c.GetBudget()) : int.MaxValue;
                Ui.BeginSection(Loc.T("他会买你的哪些物品（") + list.Count + Loc.T(" 件）"),
                    Loc.T("根据他的想买类型/指定物品/拒收名单，在你拥有的全部物品中筛选。估价 = 含零售加价的当前价值 × (1+收购价修正)。放上柜台后会叠加更多顾客相关特征，以柜台显示为准。"));
                if (c.useClientBudget) Ui.InfoRow(Loc.T("剩余预算"), budget.ToString("N0") + Loc.T("  —— 超出预算的物品他买不起（可先'让价'提高预算）"));
                long sumAfford = 0;
                foreach (var s in list.Take(80))
                {
                    GUILayout.BeginHorizontal();
                    Ui.DrawSprite(Widgets.ItemSprite(s.Item), 28, 28);
                    GUILayout.Label(s.Item.name + (s.Item.unitCount > 1 ? " ×" + s.Item.unitCount : ""), Ui.Value, GUILayout.Width(260));
                    GUILayout.Label(Loc.T("估价 ") + Ui.Col(s.Price.ToString("N0"), s.Affordable ? Ui.Good : Ui.Bad), Ui.Value, GUILayout.Width(140));
                    GUILayout.Label(s.Affordable ? (s.Reason ?? Loc.T("可成交")) : Ui.Col(Loc.T("超预算"), Ui.Bad), Ui.LabelDim, GUILayout.Width(150));
                    bool vis = s.Where != null && s.Where.Visible;
                    GUILayout.Label(Ui.Col((s.Where?.Text ?? "?") + (vis ? "" : Loc.T("（未打开）")), vis ? Ui.Dim : Ui.Warn), Ui.LabelSmall, GUILayout.Width(200));
                    var item = s.Item;
                    if (Ui.Btn(Loc.T("定位"), Loc.T("打开它所在的箱子/背包窗口，并让它闪烁几秒。"), Ui.ButtonSmall)) Safe.Run(Loc.T("定位"), () => Locator.Reveal(item));
                    if (Ui.Btn(Loc.T("放上柜台"), Loc.T("把这件物品移到前柜台（顾客侧）。"), Ui.ButtonSmall)) Game.Give(item, Game.Target.FrontCounter, true);
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    if (s.Affordable && s.Reason == null) sumAfford += s.Price;
                }
                if (list.Count == 0) Ui.Note(Loc.T("你目前没有他想要的物品。他想买：") + Game.TagList(c.clientBuyingTagList));
                if (Trade.Special.Count > 0)
                {
                    Ui.H2(Loc.T("特殊位置（") + Trade.UnreachableWanted + Loc.T(" 件，不计入上面的可卖列表）"));
                    Ui.Note(Loc.T("他也想要这些，但它们不在正常库存里：在垃圾桶、装在机器或插槽里、夜间背包、售货机等。要卖得先拿出来。"));
                    foreach (var s in Trade.Special.Take(30))
                    {
                        if (s.Item == null) continue;
                        GUILayout.BeginHorizontal();
                        Ui.DrawSprite(Widgets.ItemSprite(s.Item), 24, 24);
                        GUILayout.Label(Ui.Col("[" + (s.Where?.Kind ?? Loc.T("其它位置")) + "]", Ui.Warn), Ui.Value, GUILayout.Width(110));
                        GUILayout.Label(s.Item.name + (s.Item.unitCount > 1 ? " ×" + s.Item.unitCount : ""), Ui.Value, GUILayout.Width(220));
                        GUILayout.Label(Ui.Col(s.Where?.Text ?? "?", Ui.Dim), Ui.LabelSmall, GUILayout.Width(260));
                        var item = s.Item;
                        if (s.Where != null && s.Where.CanReveal) { if (Ui.Btn(Loc.T("定位"), Loc.T("打开它所在的容器窗口（垃圾桶、机器、售货机……）并让它闪烁。"), Ui.ButtonSmall)) Safe.Run(Loc.T("定位"), () => Locator.Reveal(item)); }
                        else GUILayout.Label(Ui.Col(Loc.T("无法打开"), Ui.Dim), Ui.LabelSmall);
                        if (Ui.Btn(Loc.T("取出到背包"), Loc.T("直接把它移到主背包，之后就能正常卖。"), Ui.ButtonSmall)) Safe.Run(Loc.T("取出"), () => Game.Give(item, Game.Target.Inventory, true));
                        GUILayout.FlexibleSpace();
                        GUILayout.EndHorizontal();
                    }
                }
                Ui.EndSection();
            }

            // ---- 柜台上他要卖的 ----
            if (c.IsClientSelling())
            {
                // 详细卡片在「上帝视角→柜台物品真相」，这里只汇总，避免两处重复
                var goods = Game.CounterItems(true).Concat(Game.CounterItems(false)).Where(i => !GeneralHelper.IsItemOwned(i)).ToList();
                var bad = goods.Where(Highlighter.IsDanger).ToList();
                Ui.BeginSection(Loc.T("他要卖给你的物品（") + goods.Count + Loc.T(" 件）"), Loc.T("顾客的货。有问题的货在游戏格子上会被红框圈出。"));
                if (goods.Count == 0) Ui.Note(Loc.T("还没放上柜台。"));
                else GUILayout.Label(bad.Count == 0 ? Ui.Col(Loc.T("全部干净：无赝品/赃物/违禁/隐藏负面缺陷。"), Ui.Good) : Ui.Col(Loc.T("有问题："), Ui.Bad) + string.Join(Loc.T("、"), bad.Select(i => i.name)), Ui.Value);
                if (goods.Count > 0 && Ui.Btn(Loc.T("查看逐件真相"), Loc.T("跳到「上帝视角→柜台物品真相」。"), Ui.ButtonSmall)) { TabGodView.Sub = 1; AdminHost.GoTo(1); }
                Ui.EndSection();
            }
        }
    }
}
