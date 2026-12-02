using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>
    /// 物品在哪：从物品往上找到最外层的格子，记下途经的容器，翻译成"主背包 › 工具箱"。
    /// 也判断它是不是"能拿来卖的库存"——游戏的 GetAllOwnedItems 还会把垃圾桶、自动售货机、夜间背包、
    /// 隐藏格、机器里装着的零件都算进去，那些东西顾客看不到你也拿不出来。
    /// </summary>
    public static class Locator
    {
        public class Place
        {
            public string Text;                         // Loc.T("主背包 › 工具箱")
            public List<GameItem> Chain = new List<GameItem>(); // 从外到内经过的容器
            public bool Sellable;                       // 能直接拿去卖
            public string Why;                          // 不能卖的原因
            public string Kind;                         // 特殊位置的类型简称：垃圾桶 / 机器里 / 插槽里 / 夜间背包 / 售货机……；普通库存为 null
            public bool Visible;                        // 物品此刻是否画在屏幕上
            public bool CanReveal => Chain.Any(c => c.contentWindow != null); // 能否通过打开容器窗口看到它
        }

        public static Place Of(GameItem it)
        {
            var p = new Place();
            if (it == null) { p.Text = "?"; return p; }
            GameInventory inv = it.parentInventory, root = null;
            bool inSlot = inv is GameSlotInventory, inMachine = false;
            int guard = 0;
            while (inv != null && guard++ < 20)
            {
                GameItem parent = Safe.Get(() => inv.GetParentItem());
                if (parent == null) { root = inv; break; }
                p.Chain.Insert(0, parent);
                if (Safe.Get(() => parent.IsGameItemType("MACHINE"))) inMachine = true;
                inv = parent.parentInventory;
            }
            string rootName = RootName(root, out bool rootSellable);
            p.Text = rootName + string.Concat(p.Chain.Select(c => " › " + c.name));
            p.Sellable = rootSellable && !inMachine && !inSlot;
            p.Why = !rootSellable ? Loc.T("在") + rootName + Loc.T("里") : inMachine ? Loc.T("装在机器里") : inSlot ? Loc.T("装在其它物品的插槽里") : null;
            p.Kind = !rootSellable ? rootName : inMachine ? Loc.T("机器里") : inSlot ? Loc.T("插槽里") : null;
            p.Visible = it is GameItemElement el && el.middle != null && Safe.Get(() => el.middle.gameObject.activeInHierarchy);
            return p;
        }

        /// <summary>最外层的格子（主背包、柜台、垃圾桶……）。</summary>
        public static GameInventory RootOf(GameItem it)
        {
            GameInventory inv = it?.parentInventory;
            int guard = 0;
            while (inv != null && guard++ < 20)
            {
                GameItem parent = Safe.Get(() => inv.GetParentItem());
                if (parent == null) return inv;
                inv = parent.parentInventory;
            }
            return null;
        }

        static string RootName(GameInventory root, out bool sellable)
        {
            sellable = false;
            var e = EmporiumEntry.Instance;
            if (root == null || e == null) return Loc.T("未知位置");
            if (root == e.invElement) { sellable = true; return Loc.T("主背包"); }
            if (root == e.frontInvinvElement) { sellable = true; return Loc.T("前柜台"); }
            if (root == e.backInvinvElement) { sellable = true; return Loc.T("后柜台"); }
            if (root == e.showcaseElement) { sellable = true; return Loc.T("展示柜"); }
            if (root == e.backInvinvElementCounter) return Loc.T("后柜台（内部计数格）");
            if (root == e.trashInvElement) return Loc.T("垃圾桶");
            if (root == e.docInvElement) return Loc.T("档案夹");
            if (root == e.vendingMachineElement) return Loc.T("自动售货机");
            if (root == e.vendingFountainElement) return Loc.T("饮料机");
            if (root == e.hiddenElement) return Loc.T("隐藏格");
            if (root == e.soldElement) return Loc.T("已售出记录");
            if (root == e.afterhourInventory || IsUnder(root, e.afterhourWindow)) return Loc.T("夜间地点背包");
            if (root == e.bazarLeftinvElement) { sellable = true; return Loc.T("左侧摊位"); }
            return Loc.T("其它位置");
        }

        static bool IsUnder(GameInventory inv, PixelWindow w) => w != null && inv is PixelElement pe && Safe.Get(() => pe.handler.FindParentWindow() == w);

        /// <summary>打开从外到内的每一层容器窗口，并让物品闪烁几秒。</summary>
        public static void Reveal(GameItem it)
        {
            var p = Of(it);
            foreach (GameItem c in p.Chain)
                if (c.contentWindow != null && !Safe.Get(() => c.contentWindow.IsVisible()))
                    Safe.Run(Loc.T("打开容器"), () => OverlayHandler.current.ShowInventory(c));
            Highlighter.Flash(it);
            Log.Add(Loc.T("定位：") + it.name + " — " + p.Text);
        }
    }
}
