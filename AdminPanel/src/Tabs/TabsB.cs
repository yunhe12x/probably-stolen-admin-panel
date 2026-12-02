using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    // ============================ 物资 ============================
    public static class TabItems
    {
        static string filter = "";
        static int cat = 0, page = 0, amount = 1, target = 0, sub = 0;
        static string preFilter = "";
        static bool gridView = true;
        static List<string> favorites = Settings.GetString("fav_items", "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();

        public static void Draw()
        {
            Ui.H1(Loc.T("物资生成"));
            sub = Ui.Tabs(sub, new[] { Loc.T("全部物品"), Loc.T("收藏"), Loc.T("预制真/假物品"), Loc.T("掉落表抽取"), Loc.T("调试套装") });
            Ui.Sep();
            if (!ItemCatalog.Built)
            {
                if (ItemCatalog.Building) { Ui.Para(Loc.T("正在建立物品目录… ") + ItemCatalog.Progress + "/" + ItemCatalog.Total + Loc.T("（分帧进行，不影响游戏）")); }
                else if (sub <= 1) { Ui.Para(Loc.T("首次使用需要建立物品目录（创建每种物品一次以读取名称和图标，约数秒）。")); if (Ui.Btn(Loc.T("建立物品目录"), null, Ui.ButtonPrimary)) AdminHost.StartRoutine(ItemCatalog.Build()); return; }
            }
            TargetBar();
            switch (sub)
            {
                case 0: if (ItemCatalog.Built) All(false); break;
                case 1: if (ItemCatalog.Built) All(true); break;
                case 2: Prebuilt(); break;
                case 3: Loot(); break;
                case 4: Kits(); break;
            }
        }

        static void TargetBar()
        {
            GUILayout.BeginHorizontal(Ui.Panel);
            GUILayout.Label(Loc.T("放到："), Ui.Label, GUILayout.Width(50));
            target = Ui.Choice(target, Game.TargetNames, 5, Ui.ButtonSmall);
            Ui.Hint(Loc.T("生成位置"), Loc.T("生成的物品放在哪里。放不下时游戏会尝试其它空位。放到前柜台可直接卖给顾客。"));
            GUILayout.Label(Loc.T("  数量："), Ui.Label, GUILayout.Width(60));
            Ui.NumberInput("amount", amount.ToString(), s => { if (int.TryParse(s, out int v) && v > 0) { amount = Math.Min(v, 999); return true; } return false; }, 60);
            Ui.Hint(Loc.T("数量"), Loc.T("可堆叠物品会合并成一堆；不可堆叠的会逐个生成。"));
            foreach (int n in new[] { 1, 5, 10, 50 }) if (GUILayout.Button(n.ToString(), Ui.ButtonSmall, GUILayout.Width(36))) amount = n;
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        public static void SpawnId(string id)
        {
            Safe.Run(Loc.T("生成 ") + id, () =>
            {
                GameItem first = ItemCatalog.Spawn(id, amount);
                if (first == null) { Log.Add(Loc.T("无法生成 ") + id); return; }
                bool stacked = first.unitCount >= amount;
                Game.Give(first, (Game.Target)target);
                if (!stacked) for (int i = 1; i < amount; i++) Game.Give(ItemCatalog.Spawn(id, 1), (Game.Target)target);
                Log.Add(Loc.T("生成 ") + ItemCatalog.NameOf(id) + " ×" + amount + " → " + Game.TargetNames[target]);
            });
        }

        static void All(bool favOnly)
        {
            GUILayout.BeginHorizontal();
            filter = Ui.TextInput("item_filter", filter, GUILayout.Width(300));
            Ui.Hint(Loc.T("搜索"), Loc.T("按中文名、英文 ID 或类别搜索，例如：邮票 / stamp / 武器"));
            string[] cats = new[] { Loc.T("全部类别") }.Concat(ItemCatalog.Categories).ToArray();
            if (GUILayout.Button(Loc.T("类别：") + cats[Mathf.Clamp(cat, 0, cats.Length - 1)], Ui.Button, GUILayout.Width(200))) cat = (cat + 1) % cats.Length;
            Ui.Hint(Loc.T("类别"), Loc.T("点击循环切换物品类别（来自游戏内部的物品目录分类）。"));
            gridView = Ui.Toggle(gridView, Loc.T("图标网格"), Loc.T("切换图标网格/列表视图。"));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            IEnumerable<ItemInfo> q = ItemCatalog.All;
            if (favOnly) q = q.Where(i => favorites.Contains(i.Id));
            if (cat > 0 && cat - 1 < ItemCatalog.Categories.Count) { string c = ItemCatalog.Categories[cat - 1]; q = q.Where(i => i.Category == c); }
            if (!string.IsNullOrEmpty(filter)) { string f = filter.ToLowerInvariant(); q = q.Where(i => i.SearchKey.Contains(f)); }
            var list = q.ToList();
            int per = gridView ? 48 : 30;
            Widgets.Pager(ref page, list.Count, per);
            if (gridView)
            {
                int cols = 8; int n = 0;
                foreach (var info in list.Skip(page * per).Take(per))
                {
                    if (n % cols == 0) GUILayout.BeginHorizontal();
                    GUILayout.BeginVertical(Ui.Panel, GUILayout.Width(118), GUILayout.Height(112));
                    // 图标格：点击即生成。Layout 阶段的矩形是占位的，只在 Repaint 时画图标
                    Rect r = GUILayoutUtility.GetRect(100, 58, GUILayout.ExpandWidth(true));
                    if (GUI.Button(r, GUIContent.none, Ui.Slot)) SpawnId(info.Id);
                    Ui.DrawSpriteIn(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10), info.Sprite);
                    GUILayout.Label(info.Name, Ui.LabelSmall, GUILayout.Width(106), GUILayout.Height(20));
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button(Loc.T("生成"), Ui.ButtonSmall)) SpawnId(info.Id);
                    if (GUILayout.Button(favorites.Contains(info.Id) ? Ui.Col("★", Ui.Accent) : "☆", Ui.ButtonSmall, GUILayout.Width(28))) ToggleFav(info.Id);
                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                    Ui.Hint(info.Name, ItemTip(info));
                    n++;
                    if (n % cols == 0) GUILayout.EndHorizontal();
                }
                if (n % cols != 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            else
            {
                foreach (var info in list.Skip(page * per).Take(per))
                {
                    GUILayout.BeginHorizontal();
                    Ui.DrawSprite(info.Sprite, 28, 28);
                    GUILayout.Label(info.Name, Ui.Value, GUILayout.Width(240));
                    GUILayout.Label(info.Id, Ui.LabelDim, GUILayout.Width(220));
                    GUILayout.Label(info.Category, Ui.LabelDim, GUILayout.Width(100));
                    GUILayout.Label(Loc.T("价值 ") + info.BaseValue, Ui.LabelDim, GUILayout.Width(90));
                    if (GUILayout.Button(Loc.T("生成"), Ui.ButtonSmall, GUILayout.Width(50))) SpawnId(info.Id);
                    if (GUILayout.Button(favorites.Contains(info.Id) ? "★" : "☆", Ui.ButtonSmall, GUILayout.Width(26))) ToggleFav(info.Id);
                    if (GUILayout.Button(Loc.T("关系"), Ui.ButtonSmall, GUILayout.Width(44))) { TabRelations.SelectId(info.Id); AdminHost.GoTo(4); }
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    Ui.Hint(info.Name, ItemTip(info));
                }
            }
        }

        static string ItemTip(ItemInfo i) => Loc.T("ID：") + i.Id + Loc.T("\n类别：") + i.Category + Loc.T("   基础价值：") + i.BaseValue + (i.ContainerW > 0 ? Loc.T("   容器 ") + i.ContainerW + "×" + i.ContainerH : "") + (i.Recipes.Count > 0 ? Loc.T("   配方 ") + i.Recipes.Count + Loc.T(" 个") : "") + "\n" + Ui.StripTags(i.Desc ?? "") + Loc.T("\n点击图标或「生成」即可生成；☆ 收藏。");

        static void ToggleFav(string id)
        {
            if (!favorites.Remove(id)) favorites.Add(id);
            Settings.SetString("fav_items", string.Join(",", favorites)); Settings.Save();
        }

        static void Prebuilt()
        {
            PrebuiltCatalog.Ensure();
            Ui.Para(Loc.T("游戏内置的'预制物品'工厂：可以精确生成正品/赝品邮票、真/假香烟、各种状态的注射器、指定水质的水、补给箱等。方法名即含义（Real=真 Fake/Counterfeit=假 Expired=过期）。"));
            preFilter = Widgets.Search("pre_filter", preFilter, Loc.T("按方法名过滤，如 Stamp / Fake / Water"));
            int n = 0;
            foreach (var e in PrebuiltCatalog.All)
            {
                if (!string.IsNullOrEmpty(preFilter) && e.Name.IndexOf(preFilter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (n % 4 == 0) GUILayout.BeginHorizontal();
                if (GUILayout.Button(e.Name, Ui.Button, GUILayout.Width(230)))
                    Safe.Run(Loc.T("预制 ") + e.Name, () => { for (int i = 0; i < amount; i++) Game.Give((GameItem)e.Method.Invoke(null, null), (Game.Target)target); Log.Add(Loc.T("生成预制 ") + e.Name + " ×" + amount); });
                Ui.Hint(e.Name, Loc.T("来源：") + e.Owner + "Helper." + e.Name + "()");
                n++;
                if (n % 4 == 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            if (n % 4 != 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
        }

        static string lootFilter = "";
        static void Loot()
        {
            Ui.Para(Loc.T("从游戏掉落表中按权重随机抽取物品（与顾客/拾荒生成货物用的是同一套表）。"));
            lootFilter = Widgets.Search("loot_filter", lootFilter, Loc.T("过滤掉落表名"));
            // 表名取自 TableMaster 中的常量（游戏内部所有掉落表 ID）
            List<string> tables = Safe.Get(() => typeof(TableMaster).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .Where(f => f.IsLiteral && f.FieldType == typeof(string)).Select(f => (string)f.GetRawConstantValue()).Where(LootRegistry.HasTable).OrderBy(s => s).ToList(), new List<string>());
            int n = 0;
            foreach (string t in tables)
            {
                if (!string.IsNullOrEmpty(lootFilter) && t.IndexOf(lootFilter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (n % 4 == 0) GUILayout.BeginHorizontal();
                if (GUILayout.Button(t, Ui.Button, GUILayout.Width(230)))
                    Safe.Run(Loc.T("掉落表 ") + t, () => { for (int i = 0; i < amount; i++) Game.Give(ItemSpawner.SpawnFromTable(t), (Game.Target)target); });
                Ui.Hint(t, Safe.Get(() => string.Join(Loc.T("、"), ModHelper.GetLootEntries(t).Take(30).Select(le => ItemCatalog.NameOf(le.id) + "(" + le.weight + ")")), Loc.T("（无法读取条目）")));
                n++;
                if (n % 4 == 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            if (n % 4 != 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            if (tables.Count == 0) Ui.Note(Loc.T("未能读取掉落表列表。"));
        }

        static void Kits()
        {
            Ui.Para(Loc.T("开发者调试面板里的成套物品（直接调用游戏自带函数，放入主背包）。"));
            var kits = new (string, string, Action)[]
            {
                (Loc.T("调试工具套装"), Loc.T("报纸、标签机、放大镜、各类鉴别指南、安保情报、通缉令"), DebugPanel.SpawnDebugKit),
                (Loc.T("走私套装"), Loc.T("安保门禁卡、解序器、走私舱"), DebugPanel.SpawnSmugglerKit),
                (Loc.T("补给箱+门禁卡"), Loc.T("五种补给箱 + 全部门禁卡"), DebugPanel.SpawnCrateAndCard),
                (Loc.T("种植套装"), Loc.T("水培机、种子、营养片、水、扩展"), DebugPanel.SpawnFarmingKit),
                (Loc.T("水培全套(已种好)"), Loc.T("4 台已经生长的水培机 + 解锁水龙头"), DebugPanel.SpawnHydroponicKit),
                (Loc.T("植物基因套装"), Loc.T("DNA 改造机、模块、写好的基因盘、改良种子"), DebugPanel.SpawnPlantDnaKit),
                (Loc.T("化学套装"), Loc.T("加热板、搅拌机、蒸发器、化学成品机、原料"), DebugPanel.SpawnChemKit),
                (Loc.T("枪械套装"), Loc.T("3D 打印机、芯片、枪械配件、弹药"), DebugPanel.SpawnGunKit),
                (Loc.T("损坏机器套装"), Loc.T("损坏的熔炉/警报/湿气农场 + 维修工具"), DebugPanel.SpawnBrokenMachineKit),
                (Loc.T("废弃机器×9"), Loc.T("三种尺寸废弃机器各 3 台 + 工具箱"), DebugPanel.SpawnRuinedMachines),
                (Loc.T("老鼠套装"), Loc.T("养鼠相关"), DebugPanel.SpawnRatKit),
                (Loc.T("水产套装"), Loc.T("水产养殖相关"), DebugPanel.SpawnAquacultureKit),
                (Loc.T("注射器（真/不可用/过期/假）"), Loc.T("四种状态的注射器各一"), DebugPanel.SpawnInjectors),
                (Loc.T("等离子电池×4"), Loc.T("随机等离子电池"), DebugPanel.SpawnPlasma),
                (Loc.T("正品邮票"), Loc.T("真邮票"), DebugPanel.SpawnGenuineStamp),
                (Loc.T("假邮票"), Loc.T("伪造邮票"), DebugPanel.SpawnFakeStamp),
                (Loc.T("正品香烟"), Loc.T("真烟"), DebugPanel.SpawnGenuineCigarette),
                (Loc.T("假香烟"), Loc.T("假烟"), DebugPanel.SpawnCounterfeitCigarette),
                (Loc.T("彩票套装"), Loc.T("彩票相关物品"), DebugPanel.SpawnLotteryKit),
                (Loc.T("香烟检查套装"), Loc.T("香烟鉴别工具"), DebugPanel.SpawnCigaretteInspectionKit),
                (Loc.T("卡带"), Loc.T("音乐卡带"), DebugPanel.SpawnMusicCassettes),
                (Loc.T("超科技物品"), Loc.T("Hypertech 物品"), DebugPanel.SpawnHypertechItems),
                (Loc.T("验水套装"), Loc.T("水质检测工具"), DebugPanel.SpawnWaterTestingKit),
            };
            int n = 0;
            foreach (var k in kits)
            {
                if (n % 4 == 0) GUILayout.BeginHorizontal();
                var act = k.Item3;
                if (GUILayout.Button(k.Item1, Ui.Button, GUILayout.Width(230))) Safe.Run(k.Item1, () => { act(); Log.Add(Loc.T("生成 ") + k.Item1); });
                Ui.Hint(k.Item1, k.Item2);
                n++;
                if (n % 4 == 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            if (n % 4 != 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
        }
    }

    // ============================ 物品关系 ============================
    public static class TabRelations
    {
        static GameItem selected; static string selectedId; static string filter = "";
        static List<string> usedIn, ownRecipes, buyers;

        public static void Select(GameItem it) { selected = it; selectedId = it?.identifier; Compute(); }
        public static void SelectId(string id) { selected = null; selectedId = id; Compute(); }

        static void Compute()
        {
            usedIn = new List<string>(); ownRecipes = new List<string>(); buyers = new List<string>();
            if (selectedId == null) return;
            GameItem probe = selected;
            bool temp = false;
            if (probe == null) { probe = Safe.Get(() => DirectoryMaster.Create<GameItem>(selectedId)); temp = probe != null; }
            if (probe == null) return;
            try
            {
                foreach (var info in ItemCatalog.All)
                {
                    foreach (var r in info.Recipes)
                    {
                        string rn = string.IsNullOrEmpty(r.customName) ? Loc.T("配方") : Ui.StripTags(r.customName);
                        if (r.requiredMaterials != null && r.requiredMaterials.Any(f => Safe.Get(() => f.Filter(probe))))
                            usedIn.Add(Loc.T("作为【材料】用于 ") + info.Name + Loc.T(" 的「") + rn + Loc.T("」"));
                        if (r.requiredTools != null && r.requiredTools.Any(f => Safe.Get(() => f.Filter(probe))))
                            usedIn.Add(Loc.T("作为【工具/能源】用于 ") + info.Name + Loc.T(" 的「") + rn + Loc.T("」"));
                    }
                }
                if (ItemCatalog.ById.TryGetValue(selectedId, out ItemInfo me))
                    foreach (var r in me.Recipes)
                        ownRecipes.Add(Loc.T("「") + (string.IsNullOrEmpty(r.customName) ? Loc.T("配方") : Ui.StripTags(r.customName)) + Loc.T("」 材料：") + string.Join(Loc.T("、"), r.requiredMaterials.Select(f => Ui.StripTags(f.displayName) + (f.amount > 0 ? "×" + f.amount : "")))
                            + (r.requiredTools.Count > 0 ? Loc.T("  工具：") + string.Join(Loc.T("、"), r.requiredTools.Select(f => Ui.StripTags(f.displayName))) : ""));
                foreach (var c in ClientCatalog.BuyersOf(probe)) buyers.Add(c.Name + Loc.T("（") + Game.FactionName(c.Faction) + Loc.T("，预算约 ") + c.Budget + (c.BuyMod != 0 ? Loc.T("，价格修正 ") + c.BuyMod + "%" : "") + Loc.T("）"));
            }
            finally { if (temp) Safe.Run(Loc.T("销毁探针"), () => probe.Destroy()); }
        }

        public static void Draw()
        {
            Ui.H1(Loc.T("物品关系与依赖"));
            if (!ItemCatalog.Built) { Ui.Para(Loc.T("需要先建立物品目录（会读取每台机器的配方）。")); if (!ItemCatalog.Building && Ui.Btn(Loc.T("建立物品目录"), null, Ui.ButtonPrimary)) AdminHost.StartRoutine(ItemCatalog.Build()); else Ui.Note(ItemCatalog.Progress + "/" + ItemCatalog.Total); return; }
            if (!ClientCatalog.Analyzed) { GUILayout.BeginHorizontal(); Ui.Note(Loc.T("尚未分析顾客偏好，'哪些顾客会买'将为空。")); if (Ui.Btn(Loc.T("分析顾客偏好"), Loc.T("创建每种顾客一次，读取想买/拒收清单（约 1-2 秒）。"), Ui.ButtonSmall)) { ClientCatalog.Analyze(); Compute(); } GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            filter = Widgets.Search("rel_filter", filter, Loc.T("搜索要查看的物品"));
            if (!string.IsNullOrEmpty(filter))
            {
                string f = filter.ToLowerInvariant(); int n = 0;
                foreach (var i in ItemCatalog.All.Where(x => x.SearchKey.Contains(f)).Take(24))
                {
                    if (n % 4 == 0) GUILayout.BeginHorizontal();
                    if (GUILayout.Button(i.Name, Ui.ButtonSmall, GUILayout.Width(220))) { SelectId(i.Id); filter = ""; }
                    n++; if (n % 4 == 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
                }
                if (n % 4 != 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            if (selectedId == null) { Ui.Para(Loc.T("在上面搜索一个物品，或在任意物品卡片上点「关系」。")); return; }
            Ui.H2(ItemCatalog.NameOf(selectedId) + "  [" + selectedId + "]");
            if (selected != null) Widgets.ItemCard(selected, false);
            Ui.BeginSection(Loc.T("可以用来做什么（") + usedIn.Count + Loc.T("）"), Loc.T("在哪些机器/工作台的配方中作为材料或工具出现。"));
            if (usedIn.Count == 0) Ui.Note(Loc.T("未发现（可能只能直接出售或使用）。"));
            foreach (var s in usedIn) GUILayout.Label("• " + s, Ui.Value);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("它自身的配方（") + ownRecipes.Count + Loc.T("）"), Loc.T("如果它是机器/工作台，这里列出它能做的东西及所需材料、工具。"));
            if (ownRecipes.Count == 0) Ui.Note(Loc.T("无"));
            foreach (var s in ownRecipes) GUILayout.Label("• " + s, Ui.Value);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("哪些顾客会买（") + buyers.Count + Loc.T("）"), Loc.T("根据顾客的想买类型/指定物品/拒收名单静态判断；实际还受预算与当天事件影响。"));
            if (buyers.Count == 0) Ui.Note(ClientCatalog.Analyzed ? Loc.T("没有常规顾客会主动收购它。") : Loc.T("请先分析顾客偏好。"));
            foreach (var s in buyers) GUILayout.Label("• " + s, Ui.Value);
            Ui.EndSection();
            if (selected != null && selected.itemFeatures != null)
            {
                Ui.BeginSection(Loc.T("识破隐藏特征需要的工具"));
                bool any = false;
                foreach (var f in selected.itemFeatures)
                {
                    string tool = Safe.Get(() => f.GetToolNeeded());
                    if (string.IsNullOrEmpty(tool)) continue;
                    any = true;
                    GUILayout.Label("• " + Ui.StripTags(Safe.Get(() => f.GetCategory())) + " → " + ItemTruth.ToolName(tool), Ui.Value);
                }
                if (!any) Ui.Note(Loc.T("无需工具 / 无隐藏特征。"));
                Ui.EndSection();
            }
            if (Ui.Btn(Loc.T("生成一件到背包"))) TabItems.SpawnId(selectedId);
        }
    }

    // ============================ 客人 ============================
    public static class TabClients
    {
        static string filter = ""; static int page;
        public static void Draw()
        {
            Ui.H1(Loc.T("顾客控制"));
            ClientCatalog.Ensure();
            StoreClient cur = Game.CurrentClient;
            if (cur != null)
            {
                Ui.BeginSection(Loc.T("当前顾客（可直接修改）"));
                Widgets.ClientCard(cur, -1);
                if (cur.useClientBudget) Ui.IntRow(Loc.T("预算"), cur.GetBudget(), v => cur.OverrideBudget(v), new Doc { Title = Loc.T("顾客预算"), Desc = Loc.T("他还能花的钱。买东西超出预算会被拒绝。") }, "budget", 100, 1000);
                Ui.IntRow(Loc.T("收购价修正 %"), cur.buyPriceModifier, v => cur.buyPriceModifier = v, Docs.Get("StoreClient.buyPriceModifier"), "buyPriceModifier", 5);
                Ui.IntRow(Loc.T("出售价修正 %"), cur.sellPriceModifier, v => cur.sellPriceModifier = v, Docs.Get("StoreClient.sellPriceModifier"), "sellPriceModifier", 5);
                Ui.BoolRow(Loc.T("拒绝一切讲价"), cur.alwaysRejectBadBargain, v => cur.alwaysRejectBadBargain = v, Docs.Get("StoreClient.alwaysRejectBadBargain"));
                Ui.BoolRow(Loc.T("讲价失败不离开"), cur.staysAfterFailedBargain, v => cur.staysAfterFailedBargain = v, Docs.Get("StoreClient.staysAfterFailedBargain"));
                Ui.BoolRow(Loc.T("是通缉犯"), cur.isWanted, v => cur.isWanted = v, Docs.Get("StoreClient.isWanted"));
                Ui.IntRow(Loc.T("举报赏金"), cur.reportReward, v => cur.reportReward = v, Docs.Get("StoreClient.reportReward"), "reportReward", 50);
                GUILayout.BeginHorizontal();
                if (Ui.Btn(Loc.T("想买：所有类型"), Loc.T("让他愿意购买任何物品（ALL_TYPE）。"))) { if (!cur.clientBuyingTagList.Contains("ALL_TYPE")) cur.clientBuyingTagList.Add("ALL_TYPE"); }
                if (Ui.Btn(Loc.T("清空拒收名单"), Loc.T("移除他的拒收类型/物品，并允许违禁品。"))) { cur.clientBlackTagList.Clear(); cur.clientBlackIdList.Clear(); cur.noAcceptingContraband = false; }
                if (Ui.Btn(Loc.T("意图→买卖都做"), Loc.T("把他的意图改为既买也卖。"))) cur.clientIntent = StoreClient.ClientIntent.SELLNBUY;
                if (Ui.Btn(Loc.T("打发走"), Loc.T("立刻让当前顾客离开（不扣声望）。"), Ui.ButtonDanger)) Safe.Run(Loc.T("打发"), () => PlayerStore.Instance.DismissCurrentClient(false));
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                Ui.EndSection();
            }

            Ui.BeginSection(Loc.T("顾客图鉴（") + ClientCatalog.All.Count + Loc.T(" 种）"),
                Loc.T("包含官方登记表与所有顾客工厂函数。「插队」= 下一位就是他；「排到最后」= 今天最后来。剧情顾客可能依赖剧情状态，强行召唤可能出现对话不连贯。"));
            GUILayout.BeginHorizontal();
            filter = Ui.TextInput("client_filter", filter, GUILayout.Width(300));
            Ui.Hint(Loc.T("搜索"), Loc.T("按名称/ID/势力搜索"));
            if (Ui.Btn(ClientCatalog.Analyzed ? Loc.T("重新分析偏好") : Loc.T("分析全部顾客偏好"), Loc.T("创建每种顾客一次以读取势力、意图、预算、想买和拒收清单。"), Ui.ButtonPrimary)) ClientCatalog.Analyze();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            var list = ClientCatalog.All.Where(c => string.IsNullOrEmpty(filter) || c.SearchKey.Contains(filter.ToLowerInvariant())).ToList();
            Widgets.Pager(ref page, list.Count, 25);
            foreach (var c in list.Skip(page * 25).Take(25))
            {
                GUILayout.BeginHorizontal(Ui.Panel);
                GUILayout.Label(Ui.B(c.Name), Ui.Value, GUILayout.Width(220));
                GUILayout.Label(c.Id, Ui.LabelDim, GUILayout.Width(230));
                if (ClientCatalog.Analyzed)
                    GUILayout.Label(c.Error != null ? Ui.Col(Loc.T("错误:") + c.Error, Ui.Bad) : Game.FactionName(c.Faction) + " · " + Game.IntentName(c.Intent) + (c.Budget > 0 ? Loc.T(" · 预算") + c.Budget : "") + (c.Wanted ? Ui.Col(Loc.T(" ·通缉"), Ui.Bad) : "") + (c.Aug ? Ui.Col(Loc.T(" ·改造人"), Ui.Bad) : ""), Ui.LabelSmall, GUILayout.Width(300));
                string tip = c.Error != null ? c.Error : (Loc.T("想买：") + Game.TagList(c.BuyTags) + (c.BuyIds.Count > 0 ? Loc.T("；指定 ") + string.Join(Loc.T("、"), c.BuyIds.Select(ItemCatalog.NameOf)) : "") + Loc.T("\n拒收：") + Game.TagList(c.BlackTags.Concat(c.BlackIds)) + Loc.T("\n收购价修正 ") + c.BuyMod + Loc.T("%  出售价修正 ") + c.SellMod + Loc.T("%  冷却 ") + c.Cooldown + Loc.T(" 天"));
                var cc = c;
                if (GUILayout.Button(Loc.T("插队"), Ui.ButtonSmall, GUILayout.Width(48))) Safe.Run(Loc.T("召唤 ") + c.Id, () => { PlayerStore.Instance.storeClientManager.AddNextClient(cc.Factory()); Log.Add(Loc.T("插队：") + cc.Name); });
                Ui.Hint(c.Name, tip);
                if (GUILayout.Button(Loc.T("排到最后"), Ui.ButtonSmall, GUILayout.Width(70))) Safe.Run(Loc.T("召唤 ") + c.Id, () => { PlayerStore.Instance.storeClientManager.clientStack.Add(cc.Factory()); Log.Add(Loc.T("排队：") + cc.Name); });
                Ui.Hint(c.Name, tip);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            Ui.EndSection();

            Ui.BeginSection(Loc.T("开发者快捷顾客"));
            var quick = new (string, Action)[]
            {
                (Loc.T("房东（并把收租日设为今天）"), DebugPanel.QueueLandlord), (Loc.T("普通卖家"), DebugPanel.QueueTrailerSeller), (Loc.T("普通买家"), DebugPanel.QueueTrailerBuyer),
                (Loc.T("安保检查"), DebugPanel.QueueTrailerInspection), (Loc.T("随机鉴定委托"), DebugPanel.QueueRandomAppraisal), (Loc.T("骗子烟贩"), DebugPanel.QueueScamCigaretteSeller),
                (Loc.T("定制枪买家"), DebugPanel.QueueCustomGunBuyer), (Loc.T("保险介绍人"), DebugPanel.QueueInsuranceIntro), (Loc.T("通缉犯 4 号剧情"), DebugPanel.QueueWanted4Intro),
            };
            int n = 0;
            foreach (var qk in quick)
            {
                if (n % 3 == 0) GUILayout.BeginHorizontal();
                var a = qk.Item2;
                if (GUILayout.Button(qk.Item1, Ui.Button, GUILayout.Width(260))) Safe.Run(qk.Item1, a);
                n++; if (n % 3 == 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            }
            if (n % 3 != 0) { GUILayout.FlexibleSpace(); GUILayout.EndHorizontal(); }
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("改造人 T1-T4 各一"), Loc.T("依次插入四个不同等级的改造人。"))) Safe.Run("aug", () => { var m = PlayerStore.Instance.storeClientManager; for (int t = 1; t <= 4; t++) m.AddNextClient(StoreClientList.CreateAugMed(t)); });
            if (Ui.Btn(Loc.T("清空今日队列"), Loc.T("移除所有排队顾客。"), Ui.ButtonDanger)) Game.Queue.Clear();
            if (Ui.Btn(Loc.T("重新生成今日顾客"), Loc.T("清空队列并按游戏规则重新生成一批顾客（相当于重掷今天的客流）。"))) Safe.Run(Loc.T("重生成"), () => { Game.Queue.Clear(); PlayerStore.Instance.storeClientManager.GenerateClient(); });
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Ui.EndSection();
        }
    }

    // ============================ 事件 ============================
    public static class TabEvents
    {
        static string filter = ""; static int inDays = 1; static bool resolved;
        public static void Draw()
        {
            StoreEventManager em = StoreStation.Instance.storeEventManager;
            Ui.H1(Loc.T("事件控制"));
            Ui.BeginSection(Loc.T("进行中的事件"), Loc.T("可以修改剩余天数或立即结束。事件会影响物价（短缺/过剩）、顾客类型、安保力量等。"));
            foreach (var e in em.GetActiveEvents().ToList())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(Ui.B(Ui.StripTags(e.GetDisplayName())) + " " + Ui.Col("[" + e.identifier + "]", Ui.Dim), Ui.Value, GUILayout.Width(380));
                Ui.Hint(Ui.StripTags(e.GetDisplayName()), Ui.StripTags(e.newsDescription) + Loc.T("\n价格影响：") + Ui.StripTags(Safe.Get(() => e.GetEventPriceEffect())) + Loc.T("\n类型 ") + e.eventType + Loc.T("  区域 ") + e.eventArea + (e.isLockDown ? Loc.T("  封锁中") : ""));
                Ui.NumberInput("dur_" + e.identifier, e.duration.ToString(), s => { if (int.TryParse(s, out int v)) { e.duration = v; return true; } return false; }, 50);
                GUILayout.Label(Loc.T("天"), Ui.LabelDim, GUILayout.Width(20));
                if (GUILayout.Button("+3", Ui.ButtonSmall, GUILayout.Width(34))) e.duration += 3;
                if (Ui.Btn(Loc.T("结束"), Loc.T("立即结束该事件（会进入冷却）。"), Ui.ButtonDanger)) Safe.Run(Loc.T("结束事件"), () => em.DeactivateEvent(e));
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            Ui.EndSection();

            Ui.BeginSection(Loc.T("事件库"), Loc.T("「立即」= 现在激活；「N 天后」= 排期（会出现在报纸预告）。不兼容的事件会被游戏拒绝。"));
            EventCatalog.Ensure();
            GUILayout.BeginHorizontal();
            filter = Ui.TextInput("ev_filter", filter, GUILayout.Width(280));
            GUILayout.Label("N =", Ui.Label, GUILayout.Width(30));
            Ui.NumberInput("ev_days", inDays.ToString(), s => { if (int.TryParse(s, out int v) && v > 0) { inDays = v; return true; } return false; }, 50);
            if (!resolved && Ui.Btn(Loc.T("读取事件名称"), Loc.T("创建每个事件对象一次以读取本地化名称和描述（不会激活）。"), Ui.ButtonSmall)) { EventCatalog.ResolveNames(); resolved = true; }
            if (Ui.Btn(Loc.T("清除全部冷却"), Loc.T("清空事件冷却表，所有事件都可以再次随机出现。"), Ui.ButtonSmall)) em.eventTracker.Clear();
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            foreach (var e in EventCatalog.All.Where(x => string.IsNullOrEmpty(filter) || x.SearchKey.Contains(filter.ToLowerInvariant())))
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(Ui.Col("[" + e.Group + "]", Ui.Dim) + " " + Ui.StripTags(e.Name), Ui.Value, GUILayout.Width(380));
                Ui.Hint(Ui.StripTags(e.Name), (e.Desc != null ? Ui.StripTags(e.Desc) + "\n" : "") + Loc.T("函数：") + e.Method + (e.Id != null ? Loc.T("  ID：") + e.Id : ""));
                bool active = e.Id != null && em.IsEventActive(e.Id);
                if (active) GUILayout.Label(Ui.Col(Loc.T("进行中"), Ui.Good), Ui.Value, GUILayout.Width(60));
                var ee = e;
                if (GUILayout.Button(Loc.T("立即"), Ui.ButtonSmall, GUILayout.Width(48))) Safe.Run(Loc.T("激活事件"), () => { em.ActivateEvent(EventCatalog.Create(ee), true, true); Log.Add(Loc.T("激活事件 ") + ee.Name); });
                if (GUILayout.Button(inDays + Loc.T(" 天后"), Ui.ButtonSmall, GUILayout.Width(70))) Safe.Run(Loc.T("排期事件"), () => { em.QueueFuturEvent(EventCatalog.Create(ee), inDays, true); Log.Add(Loc.T("排期事件 ") + ee.Name + Loc.T(" 于 ") + inDays + Loc.T(" 天后")); });
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("水处理厂故障（缺水）"), Loc.T("开发者快捷：触发缺水事件。"))) Safe.Run(Loc.T("缺水"), DebugPanel.StartWaterShortageEvent);
            if (Ui.Btn(Loc.T("冰小行星矿工返回（水过剩）"), null)) Safe.Run(Loc.T("水过剩"), DebugPanel.StartWaterSurplusEvent);
            if (Ui.Btn(Loc.T("排期一组示例事件"), Loc.T("开发者快捷：在未来几天排入 4 个事件。"))) Safe.Run(Loc.T("排期"), DebugPanel.QueueRandomFutureEvent);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Ui.EndSection();

            Ui.BeginSection(Loc.T("夜间地点事件（Afterhours）"));
            foreach (var d in Safe.Get(() => AfterhourEvents.GetAll(), new List<AfterhourEventDefinition>()))
            {
                GUILayout.BeginHorizontal();
                bool act = Safe.Get(() => AfterhourEvents.IsActive(d.id));
                GUILayout.Label(d.id + "  @" + d.locationId, Ui.Value, GUILayout.Width(380));
                if (act) { GUILayout.Label(Ui.Col(Loc.T("进行中 剩") + AfterhourEvents.GetDaysLeft(d.id) + Loc.T("天"), Ui.Good), Ui.Value, GUILayout.Width(120)); if (GUILayout.Button(Loc.T("结束"), Ui.ButtonSmall, GUILayout.Width(48))) AfterhourEvents.End(d.id); }
                else if (GUILayout.Button(Loc.T("开始"), Ui.ButtonSmall, GUILayout.Width(48))) AfterhourEvents.Start(d.id);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            Ui.EndSection();
        }
    }

    // ============================ 势力声望 ============================
    public static class TabFactions
    {
        public static void Draw()
        {
            Ui.H1(Loc.T("势力声望"));
            Ui.Para(Loc.T("声望约 −100 ~ +100。每到 ±20/40/60/80/100 解锁一个势力特性（正面或负面）。拖动滑条直接设置；锁定可防止声望变化。原版公式：声望增加×难度获取倍率，减少×损失倍率（黑市减少额外×2）。"));
            foreach (StoreReputation r in PlayerStore.Instance.storeReputations)
            {
                StoreReputation rr = r;
                Ui.BeginSection(Ui.StripTags(r.factionDisplay) + "  " + Ui.Col("[" + r.factionId + "]", Ui.Dim));
                Ui.SliderRow(Loc.T("声望"), (float)r.GetReputationExact(), -100, 100, v => { rr.SetReputation(v); StoreReputation.UpdateReputation(); }, Docs.Get("StoreReputation.amount"), "amount", true, "rep." + r.factionId);
                Ui.InfoRow(Loc.T("状态"), Ui.StripTags(Safe.Get(() => StoreReputation.GetReputationStatus(rr.GetReputation()))));
                Ui.IntRow(Loc.T("实力"), r.strength, v => rr.strength = v, Docs.Get("StoreReputation.strength"), "strength");
                Ui.IntRow(Loc.T("影响力"), r.influence, v => rr.influence = v, Docs.Get("StoreReputation.influence"), "influence", 1, 10);
                Ui.IntRow(Loc.T("行动冷却"), r.actionCooldown, v => rr.actionCooldown = v, Docs.Get("StoreReputation.actionCooldown"), "actionCooldown");
                Ui.FloatRow(Loc.T("声望损失倍率"), r.repLossMultiplier, v => rr.repLossMultiplier = v, Docs.Get("StoreReputation.repLossMultiplier"), "repLossMultiplier");
                if (r.perks != null && r.perks.Count > 0)
                {
                    GUILayout.Label(Loc.T("势力特性："), Ui.LabelDim);
                    foreach (var pk in r.perks.OrderBy(x => x.perkThreshold))
                    {
                        GUILayout.BeginHorizontal();
                        string name = Ui.StripTags(Safe.Get(() => pk.GetLocalizedPerkName(), pk.perkId));
                        GUILayout.Label((pk.isUnlocked ? Ui.Col("● ", pk.perkThreshold < 0 ? Ui.Bad : Ui.Good) : Ui.Col("○ ", Ui.Dim)) + name, Ui.Value, GUILayout.Width(260));
                        GUILayout.Label(Loc.T("阈值 ") + (pk.perkThreshold > 0 ? "+" : "") + pk.perkThreshold, Ui.LabelDim, GUILayout.Width(80));
                        GUILayout.Label(pk.perkThreshold < 0 ? Ui.Col(Loc.T("负面"), Ui.Bad) : Ui.Col(Loc.T("正面"), Ui.Good), Ui.LabelSmall, GUILayout.Width(40));
                        GUILayout.Label(Ui.StripTags(Safe.Get(() => pk.GetLocalizedDescription(), "")), Ui.LabelSmall);
                        GUILayout.EndHorizontal();
                        Ui.Hint(name, Ui.StripTags(Safe.Get(() => pk.GetLocalizedDescription(), "")) + "\n" + Ui.StripTags(Safe.Get(() => pk.GetLocalizedFlavorText(), "")) + Loc.T("\n声望") + (pk.perkThreshold < 0 ? "≤" : "≥") + pk.perkThreshold + Loc.T(" 时生效。"));
                    }
                }
                Ui.EndSection();
            }
        }
    }
}
