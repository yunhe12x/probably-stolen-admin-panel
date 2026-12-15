using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>
    /// 顾客来访记录与"叫回来"。
    /// 顾客离开时游戏会销毁他没卖掉的货（PlayerStore.RemoveNotOwnedItemFromTable），
    /// 这里在那之前把货挪进一个隐藏的格子暂存；叫回来时按原样放回柜台，并跳过会重新生成货物的开场白，避免重复刷货。
    /// </summary>
    public static class Recall
    {
        public static readonly Flag KeepGoods = new Flag("recall_keep_goods", Loc.T("顾客离开时暂存他的货"), Loc.T("顾客走时，把他留在柜台上没卖掉的货暂存起来（原版会直接销毁），叫回他时原样放回柜台：真伪、缺陷、价格都不变。"), true);

        public class Visit
        {
            public StoreClient Client;
            public string Name, Id;
            public StoreClient.ClientIntent ArrivalIntent;
            public int ArrivalBudget, LeftBudget, Day;
            public bool UsesBudget, LeftAngry;
            public GameGridInventory Goods;
            public int GoodsCount => Goods?.childItems.Count ?? 0;
        }

        public static readonly List<Visit> History = new List<Visit>(); // 最新的在前
        static readonly Dictionary<StoreClient, KeyValuePair<StoreClient.ClientIntent, int>> arrival = new Dictionary<StoreClient, KeyValuePair<StoreClient.ClientIntent, int>>();
        static Visit pending; static float pendingSeen = -1;
        static int lastDay = -1;

        public static Visit Last => History.Count > 0 ? History[0] : null;

        // ---------------- 记录 ----------------
        internal static void OnArrived()
        {
            StoreClient c = Game.CurrentClient;
            if (c == null || arrival.ContainsKey(c)) return; // 被叫回的顾客保留第一次进店时的记录
            arrival[c] = new KeyValuePair<StoreClient.ClientIntent, int>(c.clientIntent, c.useClientBudget ? Safe.Get(() => c.GetBudget()) : 0);
        }

        internal static void OnDismiss()
        {
            StoreClient c = Game.CurrentClient;
            if (c == null) return;
            bool known = arrival.TryGetValue(c, out var a);
            var arrivalIntent = known ? a.Key : c.clientIntent;
            var v = new Visit
            {
                Client = c, Name = c.displayName ?? c.identifier, Id = c.identifier,
                ArrivalIntent = arrivalIntent,
                ArrivalBudget = known ? a.Value : 0,
                UsesBudget = c.useClientBudget,
                LeftBudget = c.useClientBudget ? Safe.Get(() => c.GetBudget()) : 0,
                Day = Safe.Get(() => StoreStation.Instance.dayCounter),
                LeftAngry = c.clientIntent == StoreClient.ClientIntent.DIALOGUE && arrivalIntent != StoreClient.ClientIntent.DIALOGUE,
            };
            if (KeepGoods) Safe.Run(Loc.T("暂存顾客货物"), () => v.Goods = Stash());
            // 同一位顾客再次离开：替换旧记录（旧记录里的货已放回柜台或已暂存在新记录里）
            int old = History.FindIndex(h => h.Client == c);
            if (old >= 0) { Discard(History[old], v.Goods != null); History.RemoveAt(old); }
            History.Insert(0, v);
            while (History.Count > 20) { Discard(History[History.Count - 1], false); History.RemoveAt(History.Count - 1); }
        }

        static GameGridInventory Stash()
        {
            var e = EmporiumEntry.Instance;
            var goods = e.frontInvinvElement.childItems.Concat(e.backInvinvElement.childItems).Where(i => !GeneralHelper.IsItemOwned(i)).ToList();
            if (goods.Count == 0) return null;
            var box = new GameGridInventory(40, 40);
            box.handler.gameObject.SetActive(false); // 不显示
            foreach (GameItem it in goods)
            {
                it.parentInventory?.Expel(it);
                box.UncheckedAccept(it);
            }
            return box;
        }

        static void Discard(Visit v, bool keepGoodsObject)
        {
            if (v?.Goods == null || keepGoodsObject) return;
            Safe.Run(Loc.T("清理暂存"), () =>
            {
                // 和原版顾客离店时一样：先把你装进顾客枪械里的零件退回给你，再销毁
                foreach (GameItem it in v.Goods.childItems.ToList()) { Safe.Run(Loc.T("退回零件"), () => GunHelper.ReturnPlayerParts(it)); it.Destroy(); }
                UnityEngine.Object.Destroy(v.Goods.handler.gameObject);
            });
            v.Goods = null;
        }

        // ---------------- 叫回 ----------------
        public static string CanRecall()
        {
            if (!Game.InRun) return Loc.T("不在局内");
            if (PlayerStore.Instance.storeState != PlayerStore.StoreState.OPEN) return Loc.T("店铺没开门（开门后再叫）");
            return null;
        }

        /// <summary>把这位顾客叫回来：原样（同一个人、剩余预算、他的货）。</summary>
        public static void Bring(Visit v, bool restoreBudget)
        {
            StoreClient c = v.Client;
            c.clientIntent = v.ArrivalIntent;            // 生气离开时意图会被改成"对话"，恢复成进店时的
            c.isMainDialogueStarted = false;
            c.isBusinessComplete = false;
            c.acceptDealDialoguePlayed = false;
            if (restoreBudget && v.UsesBudget && v.ArrivalBudget > 0) c.OverrideBudget(v.ArrivalBudget);
            // 有暂存货物时换成一句简单的开场白：原开场白的结束动作会重新生成一批货
            if (v.GoodsCount > 0) c.mainDialogue = new Dialogue().SetText(c.displayName, Loc.T("……我又回来了，东西还是那些，再谈谈？"));
            Enqueue(c);
            pending = v; pendingSeen = -1;
            Log.Add(Loc.T("叫回顾客：") + v.Name + (v.GoodsCount > 0 ? Loc.T("（带回 ") + v.GoodsCount + Loc.T(" 件货）") : ""));
        }

        /// <summary>叫一位同类型的新顾客（重新生成：新的预算、新的货）。</summary>
        public static bool BringFresh(string identifier)
        {
            ClientCatalog.Ensure();
            var info = ClientCatalog.All?.FirstOrDefault(x => x.Id == identifier);
            StoreClient fresh = info != null ? Safe.Get(() => info.Factory()) : null;
            if (fresh == null) return false;
            Enqueue(fresh);
            Log.Add(Loc.T("叫来同类新顾客：") + (fresh.displayName ?? identifier));
            return true;
        }

        static void Enqueue(StoreClient c)
        {
            var q = Game.Queue;
            q.Remove(c);
            q.Insert(0, c);
            if (PlayerStore.Instance.currentClientInstance == null) PlayerStore.Instance.TryCallNextClient();
        }

        // ---------------- 每帧 ----------------
        public static void Tick()
        {
            if (!Game.InRun) { if (History.Count > 0) Clear(); return; }
            int day = Safe.Get(() => StoreStation.Instance.dayCounter, -1);
            if (lastDay != -1 && day != lastDay) Clear(); // 新的一天：昨天的顾客和暂存的货都作废
            lastDay = day;

            // 被叫回的顾客站定、开场白开始后，把暂存的货放回柜台
            if (pending == null) return;
            if (Game.CurrentClient != pending.Client) { if (!Game.Queue.Contains(pending.Client)) pending = null; return; }
            if (pendingSeen < 0) { pendingSeen = Time.realtimeSinceStartup; return; }
            if (Time.realtimeSinceStartup - pendingSeen < 1.2f || Safe.Get(() => StoreUIManager.Instance.isAboutToStartMainDialog)) return;
            Visit v = pending; pending = null;
            if (v.Goods == null) return;
            Safe.Run(Loc.T("放回顾客货物"), () =>
            {
                var e = EmporiumEntry.Instance;
                foreach (GameItem it in v.Goods.childItems.ToList())
                {
                    v.Goods.Expel(it);
                    if (GraphUtils.TryAcceptAll(e.frontInvinvElement, it) <= 0 && GraphUtils.TryAcceptAll(e.backInvinvElement, it) <= 0)
                        Game.Give(it, Game.Target.FrontCounter, false);
                }
                UnityEngine.Object.Destroy(v.Goods.handler.gameObject);
                v.Goods = null;
                PlayerStore.Instance.RefreshCounterItem();
            });
        }

        static void Clear()
        {
            foreach (var v in History) Discard(v, false);
            ResetRun();
        }

        // 场景已切换，不能把上个存档暂存的物品退到新存档。
        internal static void ResetRun()
        {
            History.Clear(); arrival.Clear(); pending = null;
            pendingSeen = lastDay = -1;
        }
    }

    [HarmonyPatch(typeof(PlayerStore), "GetNextClient")]
    static class Patch_RecallArrive { static void Postfix() { try { Recall.OnArrived(); } catch { } } }

    [HarmonyPatch(typeof(PlayerStore), "DismissCurrentClient")]
    static class Patch_RecallDismiss { static void Prefix() { try { Recall.OnDismiss(); } catch (Exception e) { Log.Error(Loc.T("记录离店顾客"), e); } } }
}
