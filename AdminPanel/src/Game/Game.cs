using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>游戏状态访问的统一入口；所有访问都判空，主菜单时不会误建单例。</summary>
    public static class Game
    {
        /// <summary>
        /// 是否在一局游戏里。按当前场景判断：主菜单是 EmporiumMenu，游戏内是 InventoryScene。
        /// 不用 NewGameData.isInMainMenu：主菜单每次加载都会把它重置为 true，
        /// 而它只在新建 PlayerStore 时才改回 false，从菜单开新局/读档时常常一直是 true。
        /// </summary>
        public static bool InRun
        {
            get
            {
                try
                {
                    if (EmporiumEntry.Instance == null) return false; // Unity 判空：上一局留下的已销毁对象也算空
                    // EmporiumEntry 只存在于游戏场景；再排除主菜单场景，防止切场景的那一帧误判
                    return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "EmporiumMenu";
                }
                catch { return false; }
            }
        }

        static EmporiumEntry lastEntry;

        /// <summary>
        /// 每帧调用：发现进入了另一局（新建/读档/回主菜单），清掉按上一局对象缓存的东西。
        /// 物品 uniqueId 每局从头编号，不清的话新物品会沿用旧物品的判定结果。
        /// </summary>
        public static void TrackRun()
        {
            EmporiumEntry cur = InRun ? EmporiumEntry.Instance : null;
            // Unity 重载场景时已销毁的旧对象也会等于 null。
            if (ReferenceEquals(cur, lastEntry)) return;
            lastEntry = cur;
            unownedCache = null;
            Locks.Clear();
            Issues.ClearCache();
            ItemCatalog.Reset();
            TabRequirements.Reset();
            TabRelations.Select(null);
            StatusHud.Reset();
            Trade.ClearCache();
            Recall.ResetRun();
            Highlighter.ClearAll();
            ScrollGrid.Clear();
            Log.Add(cur != null ? Loc.T("检测到进入游戏") : Loc.T("已回到主菜单"));
        }

        public static PlayerStore Store => InRun ? PlayerStore.Instance : null;
        public static StoreStation Station => InRun ? StoreStation.Instance : null;
        public static EmporiumEntry Entry => EmporiumEntry.Instance;
        public static StoreClientManager Clients => Store?.storeClientManager;

        public static StoreClient CurrentClient
        {
            get { try { return Store?.currentClientInstance?.GetClientBlueprint(); } catch { return null; } }
        }

        public static List<StoreClient> Queue => Clients?.clientStack ?? new List<StoreClient>();

        public static List<GameItem> OwnedItems()
        {
            try { return Entry.GetAllOwnedItems(); } catch { return new List<GameItem>(); }
        }

        /// <summary>你自己的存放区（不含柜台）：主背包、展示柜、隐藏格、夜间地点背包。</summary>
        public static List<GameInventory> StorageRoots()
        {
            var e = Entry;
            if (e == null) return new List<GameInventory>();
            return new List<GameInventory> { e.invElement, e.showcaseElement, e.hiddenElement, e.afterhourInventory }.Where(i => i != null).ToList();
        }

        public static bool InStorage(GameItem it)
        {
            GameInventory root = Locator.RootOf(it);
            return root != null && StorageRoots().Contains(root);
        }

        /// <summary>
        /// 放在你存放区里、但游戏认为不属于你的物品（只列最外层那件，里面装的随它一起算）。
        /// 原版允许把柜台上顾客的货塞进你自己的箱子/包里（主背包本身会拒收，嵌套容器不会），
        /// 塞进去的东西仍然是顾客的：带红框、不计入出售总价、不能卖也不能用，顾客走时也不会被收走。
        /// </summary>
        static List<GameItem> unownedCache; static float unownedTime = -10;

        public static List<GameItem> UnownedInStorage()
        {
            float now = Time.realtimeSinceStartup;
            if (unownedCache != null && now - unownedTime < 0.5f) return unownedCache;
            unownedTime = now;
            return unownedCache = ScanUnowned();
        }

        static List<GameItem> ScanUnowned()
        {
            var list = new List<GameItem>();
            foreach (GameInventory root in StorageRoots())
                foreach (GameItem it in Safe.Get(() => GraphUtils.FindAllChildrenType<GameItem>(root), new List<GameItem>()))
                {
                    if (it == null || Safe.Get(() => GeneralHelper.IsItemOwned(it), true)) continue;
                    GameItem parent = Safe.Get(() => it.parentInventory?.GetParentItem());
                    if (parent != null && !Safe.Get(() => GeneralHelper.IsItemOwned(parent), true)) continue; // 外层也不是你的，只列外层
                    list.Add(it);
                }
            return list;
        }

        /// <summary>设为已拥有：连同它里面装的所有东西（游戏只认最外层的标记会导致里面的东西仍是"未拥有"）。</summary>
        public static void SetOwnedDeep(GameItem item, bool owned = true)
        {
            if (item == null) return;
            GeneralHelper.SetItemOwned(item, owned);
            if (!owned) return;
            foreach (GameItem c in Safe.Get(() => item.FindAllChildItems(), new List<GameItem>())) Safe.Run(Loc.T("归属"), () => GeneralHelper.SetItemOwned(c, true));
        }

        public static int ClaimUnowned()
        {
            var list = ScanUnowned();
            foreach (GameItem it in list) SetOwnedDeep(it);
            unownedCache = null;
            if (list.Count > 0) { Issues.ClearCache(); Log.Add(Loc.T("认领未拥有物品 ") + list.Count + Loc.T(" 件：") + string.Join(Loc.T("、"), list.Take(8).Select(i => i.name))); }
            return list.Count;
        }

        public static List<GameItem> CounterItems(bool front)
        {
            try
            {
                var inv = front ? Entry.frontInvinvElement : Entry.backInvinvElement;
                return inv?.childItems?.ToList() ?? new List<GameItem>();
            }
            catch { return new List<GameItem>(); }
        }

        public static List<GameItem> AllItemsDeep(GameItem root)
        {
            var list = new List<GameItem>();
            try { list.AddRange(GraphUtils.FindAllChildrenType<GameItem>(root)); } catch { }
            return list;
        }

        public enum Target { Inventory, FrontCounter, BackCounter, Showcase, Trash }
        public static readonly string[] TargetNames = { Loc.T("主背包"), Loc.T("前柜台（顾客侧）"), Loc.T("后柜台（我方侧）"), Loc.T("橱窗"), Loc.T("垃圾桶") };

        public static bool Give(GameItem item, Target target, bool owned = true)
        {
            if (item == null || !InRun) return false;
            try
            {
                if (owned) SetOwnedDeep(item); // 预制物品/掉落表生成的容器里可能装着"未拥有"的东西
                switch (target)
                {
                    case Target.Inventory: GraphUtils.EmporiumTryAdd(item); break;
                    case Target.FrontCounter: ModHelper.MoveItemToFrontCounter(item); break;
                    case Target.BackCounter: ModHelper.MoveItemToBackCounter(item); break;
                    case Target.Showcase: ModHelper.MoveItemToDisplayCase(item); break;
                    case Target.Trash: ModHelper.MoveItemToTrash(item); break;
                }
                return true;
            }
            catch (Exception e) { Log.Error(Loc.T("放置物品 ") + item.identifier, e); return false; }
        }

        public static string FactionName(string id)
        {
            if (string.IsNullOrEmpty(id)) return Loc.T("无");
            try { string n = StoreReputation.GetFactionNameByID(id); if (!string.IsNullOrEmpty(n)) return n; } catch { }
            switch (id)
            {
                case "FACTION_LOWER_LEVEL": return Loc.T("下层居民");
                case "FACTION_UPPER_LEVEL": return Loc.T("上层居民");
                case "FACTION_SECURITY": return Loc.T("安保");
                case "FACTION_BLACK_MARKET": return Loc.T("黑市");
                case "FACTION_REVOLUTION": return Loc.T("革命军");
                case "FACTION_TOURIST": return Loc.T("游客");
                case "FACTION_CHURCH": return Loc.T("教会");
                case "FACTION_CARTEL": return Loc.T("卡特尔");
            }
            return id;
        }

        public static string IntentName(StoreClient.ClientIntent i)
        {
            switch (i)
            {
                case StoreClient.ClientIntent.BUY: return Loc.T("购买（向你买）");
                case StoreClient.ClientIntent.SELL: return Loc.T("出售（卖给你）");
                case StoreClient.ClientIntent.SELLNBUY: return Loc.T("买卖都做");
                case StoreClient.ClientIntent.INSPECTION: return Loc.T("安保检查");
                case StoreClient.ClientIntent.DIALOGUE: return Loc.T("仅对话");
                case StoreClient.ClientIntent.BARTER: return Loc.T("以物易物");
                case StoreClient.ClientIntent.RENT: return Loc.T("收房租");
                case StoreClient.ClientIntent.LOAN_SHARK: return Loc.T("高利贷");
                case StoreClient.ClientIntent.SPECIAL: return Loc.T("特殊");
                case StoreClient.ClientIntent.INFORMATION_DEALER: return Loc.T("情报贩子");
                case StoreClient.ClientIntent.PROCUREMENT_OFFER: return Loc.T("采购委托");
                case StoreClient.ClientIntent.PROCUREMENT_COLLECT: return Loc.T("采购取货");
                case StoreClient.ClientIntent.WHOLESALE: return Loc.T("批发");
                case StoreClient.ClientIntent.APPRAISAL_SERVICE: return Loc.T("鉴定委托");
                case StoreClient.ClientIntent.GUNSMITH: return Loc.T("枪械定制");
                case StoreClient.ClientIntent.EXPEDITION: return Loc.T("远征");
            }
            return i.ToString();
        }

        public static string TagName(string tag)
        {
            switch (tag)
            {
                case "FOOD": return Loc.T("食物"); case "MATERIAL": return Loc.T("材料"); case "MEDICAL": return Loc.T("医疗"); case "WEAPON": return Loc.T("武器");
                case "SUBSTANCE": return Loc.T("药物/化学品"); case "NODE": return Loc.T("节点"); case "MODULE": return Loc.T("模块"); case "ARMOR": return Loc.T("护甲");
                case "TOOL": return Loc.T("工具"); case "AMMUNITION": return Loc.T("弹药"); case "ENERGY_CELL": return Loc.T("能量电池"); case "HOUSEHOLD_GOOD": return Loc.T("家居用品");
                case "LUXURY_ITEM": return Loc.T("奢侈品"); case "MELEE_WEAPON": return Loc.T("近战武器"); case "MUNITION": return Loc.T("军火"); case "CHEMICAL_SUPPLIES": return Loc.T("化学耗材");
                case "ACCESS_CARD": return Loc.T("门禁卡"); case "NARCOTIC": return Loc.T("毒品"); case "JUNK": return Loc.T("垃圾/废品"); case "TREAT": return Loc.T("零食");
                case "BREVAGE": return Loc.T("饮料"); case "SEED": return Loc.T("种子"); case "WATER": return Loc.T("水"); case "POISON": return Loc.T("毒药"); case "MAKESHIFT": return Loc.T("自制品");
                case "ALL_TYPE": return Loc.T("所有类型"); case "ALL_TYPE_EXCEPT_CONTRABAND": return Loc.T("所有（违禁品除外）"); case "CIGARETTE_TAG": return Loc.T("香烟");
                case "ORGAN": return Loc.T("器官"); case "CONTRABAND": return Loc.T("违禁品"); case "SUPPLY_CRATE": return Loc.T("补给箱"); case "LOWTECH": return Loc.T("低科技");
                case "WATER_RATION": return Loc.T("配给水"); case "FIREARM": return Loc.T("枪械"); case "PROCESSED_FOOD": return Loc.T("加工食品"); case "ALCOHOL": return Loc.T("酒类");
                case "LOTTERY": return Loc.T("彩票");
            }
            return tag;
        }

        public static string TagList(IEnumerable<string> tags) => tags == null ? "—" : string.Join(Loc.T("、"), tags.Select(TagName));
    }
}
