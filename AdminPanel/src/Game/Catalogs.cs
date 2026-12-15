using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace AdminPanel
{
    public class ItemInfo
    {
        public string Id, Name, Category, Desc;
        public Sprite Sprite;
        public long BaseValue;
        public HashSet<string> Tags = new HashSet<string>();
        public List<CraftingRecipe> Recipes = new List<CraftingRecipe>();
        public int ContainerW, ContainerH;
        public bool Failed;
        public string SearchKey;
    }

    /// <summary>全物品目录：分帧创建每个物品一次，记录名称/图标/标签/配方/容器尺寸，随后销毁。</summary>
    public static class ItemCatalog
    {
        public static readonly List<ItemInfo> All = new List<ItemInfo>();
        public static readonly Dictionary<string, ItemInfo> ById = new Dictionary<string, ItemInfo>();
        public static readonly List<string> Categories = new List<string>();
        // 能"点在"其它物品上的工具（钥匙卡、螺丝刀、维修材料…）保留一个常驻探针，用于需求分析
        public static readonly Dictionary<string, GameItem> ToolProbes = new Dictionary<string, GameItem>();
        static List<KeyValuePair<string, string>> pending;
        public static bool Building => pending != null;
        public static bool Built { get; private set; }
        public static int Progress, Total;

        static readonly Dictionary<string, string> catNames = new Dictionary<string, string>
        {
            {"AmenitiesItemDirectory",Loc.T("生活设施")},{"AquacultureItems",Loc.T("水产养殖")},{"ArmorItemDirectory",Loc.T("护甲")},{"ConstructionItemDirectory",Loc.T("建造")},
            {"ContainerItemDirectory",Loc.T("容器/背包")},{"EquipmentDirectory",Loc.T("装备")},{"ExplosiveItemDirectory",Loc.T("爆炸物")},{"FoodItemDirectory",Loc.T("食物")},
            {"FurnitureItemDirectory",Loc.T("家具")},{"GunModDirectory",Loc.T("枪械配件")},{"GunsItemDirectory",Loc.T("枪械")},{"HusbandryDirectory",Loc.T("畜牧")},
            {"HydroponicDirectory",Loc.T("水培种植")},{"MaterialDirectory",Loc.T("材料")},{"MedsItemDirectory",Loc.T("药品")},{"MeleeWeaponItemDirectory",Loc.T("近战武器")},
            {"MiscItemDirectory",Loc.T("杂项")},{"ModItemDirectory",Loc.T("Mod 物品")},{"ModuleDirectory",Loc.T("机器模块")},{"OrganDirectory",Loc.T("器官")},
            {"RuinedMachineDirectory",Loc.T("损坏机器")},{"ShipSystemDirectory",Loc.T("飞船系统")},{"ToolDirectory",Loc.T("工具")},{"KeyItemDirectory",Loc.T("关键物品")},
            {"ShipItemDirectory",Loc.T("飞船物品")},{"StationMachinery",Loc.T("站内机器")},{"TechnicianBackpackDirectory",Loc.T("技师背包")},{"UnusedDirectory",Loc.T("未使用(开发残留)")},
            {"WineDirectory",Loc.T("酿酒")},{"PlayerAbilityItemDirectory",Loc.T("玩家能力")},{"NpcCharacterItemDirectory",Loc.T("NPC 角色")},{"PlayerCharacterItemDirectory",Loc.T("玩家角色")},
        };

        public static string CatName(string cls) => catNames.TryGetValue(cls, out string n) ? n : cls;

        // 场景卸载会销毁探针。目录、配方和图标也不能跨局复用。
        internal static void Reset(bool destroyProbes = false)
        {
            if (destroyProbes)
                foreach (var p in ToolProbes.Values) { try { p.Destroy(); } catch { } }
            pending = null;
            Built = false;
            Progress = Total = 0;
            All.Clear();
            ById.Clear();
            Categories.Clear();
            ToolProbes.Clear();
            Requirements.ClearCache();
        }

        public static void BeginBuild()
        {
            if (Building || !Game.InRun || AdminHost.Quitting) return;
            Reset(destroyProbes: true);
            pending = new List<KeyValuePair<string, string>>();
        }

        // 只在面板自身的 LateUpdate 内分批处理，不在 GUI 回调里创建样本。
        internal static void Tick()
        {
            if (!Building) return;
            if (!Game.InRun) { Reset(); return; }
            try
            {
                if (Total == 0)
                {
                    foreach (string cls in DirectoryMaster.GetDictionaryClassNameList<GameItem>())
                        foreach (string id in DirectoryMaster.GetIdentifierList<GameItem>(cls))
                            if (!string.IsNullOrEmpty(id)) pending.Add(new KeyValuePair<string, string>(id, CatName(cls)));
                    Total = pending.Count;
                    if (Total == 0) { Reset(); Log.Add(Loc.T("无法读取物品目录，请稍后重试。")); return; }
                }
                ReadBatch();
                if (Progress < Total) return;
                Categories.Sort(StringComparer.Ordinal);
                All.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
                pending = null;
                Built = true;
                Requirements.ClearCache();
                Log.Add(Loc.T("物品目录建立完成：") + All.Count + Loc.T(" 种"));
            }
            catch (Exception e)
            {
                Reset(destroyProbes: true);
                Log.Error(Loc.T("读取物品目录"), e);
            }
        }

        static void ReadBatch()
        {
            int end = Math.Min(Total, Progress + 12);
            for (; Progress < end; Progress++)
            {
                var p = pending[Progress];
                if (ById.ContainsKey(p.Key)) continue;
                ItemInfo info = new ItemInfo { Id = p.Key, Category = p.Value };
                GameItem probe = null;
                try
                {
                    probe = DirectoryMaster.Create<GameItem>(p.Key);
                    if (probe != null)
                    {
                        info.Name = probe.name;
                        info.Desc = probe.shortDescription;
                        info.BaseValue = probe.unitValue;
                        if (probe is GameItemElement el && el.background != null && el.background.image != null) info.Sprite = el.background.image.sprite;
                        if (probe.state != null) foreach (var kv in probe.state.dict) if (kv.Value != null && kv.Value.IsEnabled()) info.Tags.Add(kv.Key);
                        if (probe.recipeManager != null && probe.recipeManager.availableRecipes != null) info.Recipes.AddRange(probe.recipeManager.availableRecipes);
                        if (probe.contentWindow != null && probe.contentWindow.childElement is GameGridInventory g && g.inventoryShape != null)
                        { info.ContainerW = g.inventoryShape.width; info.ContainerH = g.inventoryShape.height; }
                    }
                    else info.Failed = true;
                    if (probe != null && probe.canThisTargetItemFunc != null)
                    {
                        try { GeneralHelper.SetItemOwned(probe, true); } catch { }
                        ToolProbes[p.Key] = probe; probe = null;
                    }
                }
                catch { info.Failed = true; }
                finally
                {
                    if (probe != null)
                    {
                        try { foreach (GameItem c in GraphUtils.FindAllChildrenType<GameItem>(probe)) c.Destroy(); probe.Destroy(); } catch { }
                    }
                }
                if (string.IsNullOrEmpty(info.Name)) info.Name = p.Key;
                info.SearchKey = (info.Id + " " + info.Name + " " + info.Category).ToLowerInvariant();
                All.Add(info); ById[info.Id] = info;
                if (!Categories.Contains(info.Category)) Categories.Add(info.Category);
            }
        }

        public static string NameOf(string id) => ById.TryGetValue(id ?? "", out ItemInfo i) ? i.Name : id;

        public static GameItem Spawn(string id, int amount)
        {
            GameItem item = null;
            try { item = DirectoryMaster.Item(id); } catch { }
            if (item == null) { try { item = ItemSpawner.Spawn(id); } catch { } }
            if (item != null && amount > 1) { try { item.SetAmount(amount); } catch { } }
            return item;
        }
    }

    /// <summary>预制物品（真/假邮票、香烟、注射器等）：反射 PreBuiltItemHelper/WaterPremadeHelper 中无参返回 GameItem 的静态方法。</summary>
    public static class PrebuiltCatalog
    {
        public class Entry { public string Name, Owner; public MethodInfo Method; }
        public static List<Entry> All;

        public static void Ensure()
        {
            if (All != null) return;
            All = new List<Entry>();
            Add(typeof(PreBuiltItemHelper).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("预制"));
            Add(typeof(WaterPremadeHelper).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("水"));
            All.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        }

        static void Add(MethodInfo[] ms, string owner)
        {
            foreach (var m in ms)
                if (m.ReturnType == typeof(GameItem) && m.GetParameters().Length == 0)
                    All.Add(new Entry { Name = m.Name, Owner = owner, Method = m });
        }
    }

    public class ClientInfo
    {
        public string Id, Name, Faction, Sprite, Error;
        public StoreClient.ClientIntent Intent;
        public List<string> BuyTags = new List<string>(), BuyIds = new List<string>(), BlackTags = new List<string>(), BlackIds = new List<string>();
        public int Budget, BuyMod, SellMod, Cooldown;
        public bool Wanted, Aug, Security;
        public Func<StoreClient> Factory;
        public string SearchKey;
    }

    /// <summary>客人目录：storeClientDict（官方登记） + 各 StoreClientList* 类中无参工厂方法（反射）。</summary>
    public static class ClientCatalog
    {
        public static List<ClientInfo> All;
        public static bool Analyzed;

        public static void Ensure()
        {
            if (All != null) return;
            All = new List<ClientInfo>();
            var seen = new HashSet<string>();
            try
            {
                foreach (var kv in StoreClientListDict.storeClientDict)
                {
                    seen.Add(kv.Key);
                    All.Add(new ClientInfo { Id = kv.Key, Factory = kv.Value, Name = Safe.Get(() => StoreClientListDict.GetClientDisplayName(kv.Key), kv.Key) });
                }
            }
            catch (Exception e) { Log.Error(Loc.T("读取客人登记表"), e); }
            AddFactories(typeof(StoreClientList).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("常规"), seen);
            AddFactories(typeof(StoreClientListStory).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("剧情"), seen);
            AddFactories(typeof(StoreClientUniqueList).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("独特"), seen);
            AddFactories(typeof(StoreClientListMinor).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("次要"), seen);
            AddFactories(typeof(StoreClientListSpec).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("特殊"), seen);
            AddFactories(typeof(StoreClientListWanted).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("通缉"), seen);
            AddFactories(typeof(StoreClientListGun).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("枪械"), seen);
            AddFactories(typeof(StoreClientListBarter).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("易物"), seen);
            AddFactories(typeof(StoreClientListCartel).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("卡特尔"), seen);
            AddFactories(typeof(StoreClientListChurch).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("教会"), seen);
            AddFactories(typeof(StoreClientListRev).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("革命军"), seen);
            AddFactories(typeof(StoreClientListSecurity).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("安保"), seen);
            AddFactories(typeof(StoreClientListSupplier).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("供应商"), seen);
            AddFactories(typeof(StoreClientListSurplus).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("过剩"), seen);
            AddFactories(typeof(StoreClientListShortage).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("短缺"), seen);
            AddFactories(typeof(StoreClientListTier).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("分级"), seen);
            AddFactories(typeof(StoreClientListTierSubstance).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("分级药物"), seen);
            AddFactories(typeof(StoreClientListTierWeapon).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("分级武器"), seen);
            AddFactories(typeof(StoreClientListEvent).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("事件"), seen);
            AddFactories(typeof(StoreClientListAppraisal).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("鉴定"), seen);
            AddFactories(typeof(StoreClientListInformation).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("情报"), seen);
            AddFactories(typeof(StoreClientListMorning).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("早晨"), seen);
            AddFactories(typeof(StoreClientListProcurement).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("采购"), seen);
            AddFactories(typeof(StoreClientListWater).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("水"), seen);
            foreach (var c in All) c.SearchKey = (c.Id + " " + c.Name).ToLowerInvariant();
        }

        static void AddFactories(MethodInfo[] ms, string group, HashSet<string> seen)
        {
            foreach (var m in ms)
            {
                if (m.ReturnType != typeof(StoreClient) || m.GetParameters().Length != 0) continue;
                string id = group + ":" + m.Name;
                if (!seen.Add(id)) continue;
                MethodInfo mm = m;
                All.Add(new ClientInfo { Id = id, Name = m.Name.Replace("Create", ""), Factory = () => (StoreClient)mm.Invoke(null, null) });
            }
        }

        /// <summary>真正创建每个客人一次以读取其偏好（只在局内可用）。</summary>
        public static void Analyze()
        {
            Ensure();
            int ok = 0;
            foreach (var c in All)
            {
                try
                {
                    StoreClient s = c.Factory();
                    if (s == null) { c.Error = Loc.T("工厂返回空"); continue; }
                    Fill(c, s); ok++;
                }
                catch (Exception e) { c.Error = (e.InnerException ?? e).Message; }
            }
            Analyzed = true;
            foreach (var c in All) c.SearchKey = (c.Id + " " + c.Name + " " + Game.FactionName(c.Faction)).ToLowerInvariant();
            Log.Add(Loc.T("客人偏好分析完成：") + ok + "/" + All.Count);
        }

        public static void Fill(ClientInfo c, StoreClient s)
        {
            if (!string.IsNullOrEmpty(s.displayName)) c.Name = s.displayName;
            c.Faction = s.clientFaction; c.Intent = s.clientIntent;
            c.BuyTags = s.clientBuyingTagList?.ToList() ?? new List<string>(); c.BuyIds = s.clientBuyingIdList?.ToList() ?? new List<string>();
            c.BlackTags = s.clientBlackTagList?.ToList() ?? new List<string>(); c.BlackIds = s.clientBlackIdList?.ToList() ?? new List<string>();
            c.Budget = Safe.Get(() => s.GetBudget()); c.BuyMod = s.buyPriceModifier; c.SellMod = s.sellPriceModifier; c.Cooldown = s.cooldown;
            c.Wanted = s.isWanted; c.Aug = s.isAug; c.Security = s.isSecurity; c.Sprite = s.spriteName;
        }

        /// <summary>哪些客人类型会买这个物品（基于标签/ID/黑名单的静态判断）。</summary>
        public static List<ClientInfo> BuyersOf(GameItem item)
        {
            var list = new List<ClientInfo>();
            if (!Analyzed || item == null) return list;
            foreach (var c in All)
            {
                if (c.Error != null) continue;
                if (c.Intent != StoreClient.ClientIntent.BUY && c.Intent != StoreClient.ClientIntent.SELLNBUY) continue;
                if (c.BlackIds.Contains(item.identifier) || c.BlackTags.Any(t => Safe.Get(() => item.IsTag(t)))) continue;
                bool buys = c.BuyTags.Contains("ALL_TYPE") || c.BuyIds.Contains(item.identifier)
                    || (c.BuyTags.Contains("ALL_TYPE_EXCEPT_CONTRABAND") && !Safe.Get(() => item.IsTag("CONTRABAND")))
                    || c.BuyTags.Any(t => Safe.Get(() => item.IsTag(t)));
                if (buys) list.Add(c);
            }
            return list;
        }
    }

    /// <summary>事件目录：各 EventList* 类中无参返回 StoreEvent 的静态方法。</summary>
    public static class EventCatalog
    {
        public class Entry { public string Group, Method, Name, Id, Desc; public MethodInfo M; public string SearchKey; }
        public static List<Entry> All;

        public static void Ensure()
        {
            if (All != null) return;
            All = new List<Entry>();
            Add(typeof(EventListNormal).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("普通"));
            Add(typeof(EventListSpecial).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("特殊"));
            Add(typeof(EventListThreat).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("威胁"));
            Add(typeof(EventListUnique).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("唯一"));
            Add(typeof(EventListCosmetic).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("装饰性"));
            Add(typeof(EventListInnate).GetMethods(BindingFlags.Public | BindingFlags.Static), Loc.T("固有"));
        }

        static void Add(MethodInfo[] methods, string group)
        {
            foreach (var m in methods)
            {
                if (m.ReturnType != typeof(StoreEvent) || m.GetParameters().Length != 0) continue;
                var e = new Entry { Group = group, Method = m.Name, M = m, Name = m.Name.Replace("Create", "") };
                All.Add(e);
                e.SearchKey = (e.Method + " " + e.Group).ToLowerInvariant();
            }
        }

        public static StoreEvent Create(Entry e)
        {
            StoreEvent ev = (StoreEvent)e.M.Invoke(null, null);
            if (ev != null)
            {
                e.Id = ev.identifier; e.Name = Safe.Get(() => ev.GetDisplayName(), e.Name); e.Desc = ev.newsDescription;
                e.SearchKey = (e.Method + " " + e.Group + " " + e.Name + " " + e.Id).ToLowerInvariant();
            }
            return ev;
        }

        /// <summary>预读名称（创建事件对象但不激活）。</summary>
        public static void ResolveNames()
        {
            Ensure();
            foreach (var e in All) { try { Create(e); } catch { } }
        }
    }
}
