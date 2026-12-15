using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    // ============================ 需求与用途 ============================
    public static class TabRequirements
    {
        static int sub, page;
        static List<GameItem> pending; static float pendingTime;
        static string toolFilter = "", queryFilter = "";
        static GameItem toolSelected;
        static string queryId; static GameItem queryProbe;

        internal static void Reset()
        {
            pending = null;
            toolSelected = queryProbe = null;
            queryId = null;
            page = 0;
        }

        public static void Draw()
        {
            Ui.H1(Loc.T("需求与用途"));
            sub = Ui.Tabs(sub, new[] { Loc.T("待处理事项"), Loc.T("门禁卡对照"), Loc.T("我的工具能用在哪"), Loc.T("查询任意物品") });
            Ui.Sep();
            switch (sub)
            {
                case 0: Pending(); break;
                case 1: Keycards(); break;
                case 2: Tools(); break;
                case 3: Query(); break;
            }
        }

        static void Pending()
        {
            Ui.Para(Loc.T("扫描你拥有的全部物品，列出「卡住」的：上锁的补给箱/加固容器、损坏机器、缺电机器、反应堆告急、碎石堆、坏笼子等。每项显示需要什么、你是否持有，并可一键获取所需物品或直接管理员解决。"));
            if (pending == null || Time.realtimeSinceStartup - pendingTime > 2f)
            {
                pending = Game.OwnedItems().Where(i => i != null && Requirements.Analyze(i).Any(r => r.Blocking)).ToList();
                pendingTime = Time.realtimeSinceStartup;
            }
            // 修复或解锁后，缓存里的物品可能已没有阻塞项。
            var groups = pending.Select(i => Requirements.Analyze(i).FirstOrDefault(r => r.Blocking))
                .Where(r => r != null).GroupBy(r => Ui.StripTags(r.Title).Split('（')[0]).ToList();
            GUILayout.BeginHorizontal();
            foreach (var g in groups) GUILayout.Label(Ui.Col(g.Key + " ×" + g.Count(), Ui.Warn) + "   ", Ui.Value);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (pending.Count == 0) { Ui.Para(Ui.Col(Loc.T("没有卡住的物品。"), Ui.Good)); return; }
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("全部补给箱强制开锁"), Loc.T("对你拥有的所有上锁补给箱执行开锁（等同用对应门禁卡打开）。"), Ui.ButtonPrimary))
                Safe.Run(Loc.T("批量开锁"), () => { int n = 0; foreach (var i in pending.Where(x => x.IsTag("LOCKED_CONTAINER_TAG"))) { LockHelper.UnlockContainer(i); n++; } Log.Add(Loc.T("批量开锁 ") + n + Loc.T(" 个")); pending = null; });
            if (Ui.Btn(Loc.T("缺电机器全部插上能量信用"), Loc.T("给每台缺电机器生成一个扩展能量信用并尝试放入其电源槽。")))
                Safe.Run(Loc.T("批量供电"), () =>
                {
                    foreach (var m in pending.Where(x => MachineHelper.GetBatterySlot(x) != null && !MachineHelper.HasBattery(x)))
                        GraphUtils.TryAcceptAll(MachineHelper.GetBatterySlot(m), PreBuiltItemHelper.EnergyCreditExt());
                    pending = null;
                });
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (pending == null) return;
            Widgets.Pager(ref page, pending.Count, 12);
            foreach (var it in pending.Skip(page * 12).Take(12)) Widgets.ItemCard(it);
        }

        static void Keycards()
        {
            Ui.Para(Loc.T("补给箱的锁 → 能打开它的门禁卡 / 加密模块。指挥部（COMMAND）门禁卡可以打开任何锁。数字为你当前持有数量与持有的该类上锁箱子数量。"));
            var crates = Game.OwnedItems().Where(i => Safe.Get(() => i.IsTag("LOCKED_CONTAINER_TAG") && i.GetTagReadonly("LOCK_STATUS").GetBool())).ToList();
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("锁"), Ui.LabelDim, GUILayout.Width(100)); GUILayout.Label(Loc.T("上锁箱子"), Ui.LabelDim, GUILayout.Width(90));
            GUILayout.Label(Loc.T("门禁卡"), Ui.LabelDim, GUILayout.Width(260)); GUILayout.Label(Loc.T("加密模块"), Ui.LabelDim, GUILayout.Width(260));
            GUILayout.EndHorizontal();
            foreach (var kv in Requirements.LockKeycards)
            {
                int boxes = crates.Count(c => Safe.Get(() => c.GetTagReadonly("LOCK_ID").GetString()) == kv.Key);
                GUILayout.BeginHorizontal(Ui.Panel);
                GUILayout.Label(Requirements.LockName(kv.Key), Ui.Value, GUILayout.Width(100));
                GUILayout.Label(boxes > 0 ? Ui.Col(boxes.ToString(), Ui.Warn) : "0", Ui.Value, GUILayout.Width(90));
                GUILayout.Label(Requirements.NeedText(kv.Value), Ui.Value, GUILayout.Width(260));
                string cm = Requirements.LockCryptos.TryGetValue(kv.Key, out string c2) ? c2 : null;
                GUILayout.Label(cm != null ? Requirements.NeedText(cm) : "—", Ui.Value, GUILayout.Width(260));
                string kid = kv.Value;
                if (GUILayout.Button(Loc.T("生成门禁卡"), Ui.ButtonSmall, GUILayout.Width(80))) Safe.Run(Loc.T("门禁卡"), () => Game.Give(ItemCatalog.Spawn(kid, 1), Game.Target.Inventory));
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            Ui.Note(Loc.T("门禁卡和补给箱的来源：拾荒、顾客出售、夜间地点、开发者「补给箱+门禁卡」套装（物资→调试套装）。"));
        }

        static void Tools()
        {
            Ui.Para(Loc.T("选一件你拥有的物品（工具、钥匙、材料……），查看它能作用于你的哪些物品，以及作用效果。判定直接调用游戏里该物品的可作用函数（canThisTargetItemFunc），与游戏内拖拽使用一致。"));
            toolFilter = Widgets.Search("tool_filter", toolFilter, Loc.T("过滤你的物品"));
            var tools = Game.OwnedItems().Where(i => i != null && i.canThisTargetItemFunc != null).GroupBy(i => i.identifier).Select(g => g.First()).ToList();
            if (!string.IsNullOrEmpty(toolFilter)) tools = tools.Where(i => (i.name + i.identifier).IndexOf(toolFilter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            int n = 0;
            foreach (var t in tools.Take(60))
            {
                if (n % 5 == 0) GUILayout.BeginHorizontal();
                if (GUILayout.Button(t.name, t == toolSelected ? Ui.ButtonPrimary : Ui.ButtonSmall, GUILayout.Width(180))) toolSelected = t;
                n++; if (n % 5 == 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            if (n % 5 != 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            if (tools.Count == 0) Ui.Note(Loc.T("你目前没有可作用于其它物品的工具类物品。"));
            if (toolSelected == null) return;
            Ui.Sep();
            Ui.H2(toolSelected.name);
            string eff = Requirements.ToolEffect(toolSelected.identifier);
            if (eff != null) Ui.Para(Loc.T("作用：") + eff);
            var targets = Requirements.TargetsOf(toolSelected);
            Ui.Para(Loc.T("可以用在你的 ") + targets.Count + Loc.T(" 件物品上："));
            foreach (var t in targets.Take(40))
            {
                GUILayout.BeginHorizontal();
                Ui.DrawSprite(Widgets.ItemSprite(t), 26, 26);
                GUILayout.Label(t.name + "  " + Ui.Col("[" + t.identifier + "]", Ui.Dim), Ui.Value);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
        }

        static void Query()
        {
            Ui.Para(Loc.T("查询任意物品（不必持有）：它会被什么卡住、需要什么，以及哪些工具能用在它上面。会临时生成一个样本来分析，分析完自动销毁。"));
            if (!ItemCatalog.Built) { if (!ItemCatalog.Building && Ui.Btn(Loc.T("建立物品目录"), null, Ui.ButtonPrimary)) ItemCatalog.BeginBuild(); else Ui.Note(Loc.T("建立中 ") + ItemCatalog.Progress + "/" + ItemCatalog.Total); return; }
            queryFilter = Widgets.Search("query_filter", queryFilter, Loc.T("搜索物品"));
            if (!string.IsNullOrEmpty(queryFilter))
            {
                string f = queryFilter.ToLowerInvariant(); int n = 0;
                foreach (var i in ItemCatalog.All.Where(x => x.SearchKey.Contains(f)).Take(24))
                {
                    if (n % 4 == 0) GUILayout.BeginHorizontal();
                    if (GUILayout.Button(i.Name, Ui.ButtonSmall, GUILayout.Width(220))) SetQuery(i.Id);
                    n++; if (n % 4 == 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
                }
                if (n % 4 != 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            if (queryProbe == null) return;
            Ui.Sep();
            Ui.H2(queryProbe.name + "  [" + queryId + "]");
            Widgets.ReqLines(queryProbe, true);
            if (Requirements.Analyze(queryProbe).Count == 0) Ui.Note(Loc.T("该物品本身没有锁/损坏/供电等需求（注意：样本是全新状态，实际物品的锁、损坏程度可能不同）。"));
            if (ItemCatalog.ToolProbes.TryGetValue(queryId, out GameItem asTool))
            {
                string eff = Requirements.ToolEffect(queryId);
                var tg = Requirements.TargetsOf(asTool);
                Ui.Para(Ui.Col(Loc.T("它是一件工具/可作用物品。"), Ui.Info) + (eff != null ? Loc.T(" 作用：") + eff : "") + Loc.T("  可用在你当前的 ") + tg.Count + Loc.T(" 件物品上") + (tg.Count > 0 ? Loc.T("：") + string.Join(Loc.T("、"), tg.Take(15).Select(x => x.name)) : Loc.T("。")));
            }
            var rel = ItemCatalog.ById.TryGetValue(queryId, out ItemInfo info) ? info : null;
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("生成到背包"), null, Ui.ButtonPrimary)) TabItems.SpawnId(queryId);
            if (Ui.Btn(Loc.T("查看配方关系"), null)) { TabRelations.SelectId(queryId); AdminHost.GoTo(4); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        static void SetQuery(string id)
        {
            if (queryProbe != null) { var old = queryProbe; Safe.Run(Loc.T("销毁样本"), () => old.Destroy()); }
            queryId = id; queryProbe = null;
            Safe.Run(Loc.T("创建样本"), () => { queryProbe = DirectoryMaster.Create<GameItem>(id); if (queryProbe != null) GeneralHelper.SetItemOwned(queryProbe, true); });
            queryFilter = "";
        }
    }
}
