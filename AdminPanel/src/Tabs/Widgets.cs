using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    public static class Widgets
    {
        static readonly HashSet<int> expandedItems = new HashSet<int>();
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        public static Sprite ClientSprite(StoreClient c)
        {
            string key = c.spriteName;
            if (string.IsNullOrEmpty(key) && c.possibleSprites != null && c.possibleSprites.Count > 0) key = c.possibleSprites[0];
            if (string.IsNullOrEmpty(key)) return null;
            if (spriteCache.TryGetValue(key, out Sprite s)) return s;
            try { if (SpriteDict.Instance != null && SpriteDict.Instance.spriteDictionary.TryGetValue(key, out s)) spriteCache[key] = s; } catch { }
            return s;
        }

        public static Sprite ItemSprite(GameItem it)
        {
            try { if (it is GameItemElement el && el.background != null && el.background.image != null) return el.background.image.sprite; } catch { }
            if (it != null && ItemCatalog.ById.TryGetValue(it.identifier ?? "", out ItemInfo i)) return i.Sprite;
            return null;
        }

        /// <summary>顾客卡片：身份、意图、预算、偏好与隐藏身份。</summary>
        public static void ClientCard(StoreClient c, int index, Action extraButtons = null)
        {
            if (c == null) return;
            GUILayout.BeginHorizontal(Ui.Section);
            Ui.DrawSprite(ClientSprite(c), 72, 72);
            GUILayout.Space(6);
            GUILayout.BeginVertical();
            string head = (index >= 0 ? Ui.Col("#" + (index + 1) + " ", Ui.Dim) : "") + Ui.B(c.displayName ?? c.identifier) + "  " + Ui.Col("[" + c.identifier + "]", Ui.Dim);
            GUILayout.Label(head, Ui.Value);
            var flags = new List<string>();
            if (c.isWanted) flags.Add(Ui.Col(Loc.T("⚠ 通缉犯") + (string.IsNullOrEmpty(c.realName) ? "" : Loc.T("「") + c.realName + Loc.T("」")) + Loc.T("：举报赏金 ") + c.reportReward + Loc.T("，可勒索") + (c.isStealthWanted ? Loc.T("（伪装过，海报上认不出）") : ""), Ui.Bad));
            if (c.isAug) flags.Add(Ui.Col(Loc.T("⚠ 伪装改造人 T") + c.augTier + (c.isAugScanned ? Loc.T("（已扫描）") : Loc.T("（未扫描）")) + Loc.T("：拒绝讲价，威胁必成功"), Ui.Bad));
            if (c.isSecurity) flags.Add(Ui.Col(Loc.T("安保人员") + (c.isLazyInspector ? Loc.T("(懒惰检查员)") : ""), Ui.Warn));
            if (c.isSentenceOfficer) flags.Add(Ui.Col(Loc.T("判决警官"), Ui.Bad));
            if (!string.IsNullOrEmpty(c.eventSourceId)) flags.Add(Ui.Col(Loc.T("事件顾客（讲价 +15%）"), Ui.Info));
            if (c.IsClientAddict) flags.Add(Ui.Col(Loc.T("成瘾者"), Ui.Warn));
            if (flags.Count > 0) GUILayout.Label(string.Join("   ", flags), Ui.Value);

            string budget = c.useClientBudget ? Ui.Col(Safe.Get(() => c.GetBudget()).ToString("N0"), Ui.Good) : Ui.Col(Loc.T("不限"), Ui.Good);
            GUILayout.Label(Loc.T("势力 ") + Ui.Col(Game.FactionName(c.clientFaction), Ui.Info) + Loc.T("   意图 ") + Ui.Col(Game.IntentName(c.clientIntent), Ui.Accent)
                + Loc.T("   预算 ") + budget + (c.clientCash != 0 ? Loc.T("   现金 ") + c.clientCash : "")
                + (c.buyPriceModifier != 0 ? Loc.T("   收购价修正 ") + c.buyPriceModifier + "%" : "") + (c.sellPriceModifier != 0 ? Loc.T("   出售价修正 ") + c.sellPriceModifier + "%" : "")
                + (c.isOfferWholesale ? Loc.T("   批发折扣 ") + c.wholesaleDiscount + "%" : ""), Ui.Value);
            Ui.Hint(Loc.T("顾客概况"), Loc.T("势力：交易会影响该势力声望。\n意图：决定他是来买、卖还是别的。\n预算：他最多能花多少（不限 = 没有预算限制）。\n收购/出售价修正：在物品价值基础上的百分比调整。"));

            if (c.IsClientBuying())
            {
                string want = Game.TagList(c.clientBuyingTagList);
                if (c.clientBuyingIdList != null && c.clientBuyingIdList.Count > 0) want += (want.Length > 0 ? Loc.T("；") : "") + Loc.T("指定:") + string.Join(Loc.T("、"), c.clientBuyingIdList.Select(ItemCatalog.NameOf));
                GUILayout.Label(Loc.T("想买：") + Ui.Col(string.IsNullOrEmpty(want) ? Loc.T("（由特殊逻辑决定）") : want, Ui.Good), Ui.Value);
                if (c.clientNegociationCheck != null && c.clientNegociationCheck.Count > 0)
                    GUILayout.Label(Loc.T("会检查：") + Ui.Col(string.Join(Loc.T("、"), c.clientNegociationCheck.Select(ItemTruth.ToolName)), Ui.Warn) + Ui.Col(Loc.T("  — 卖给他的货若有对应的隐藏缺陷会被当场揭穿（−1 声望）"), Ui.Dim), Ui.Value);
            }
            var black = new List<string>();
            if (c.clientBlackTagList != null) black.AddRange(c.clientBlackTagList.Select(Game.TagName));
            if (c.clientBlackIdList != null) black.AddRange(c.clientBlackIdList.Select(ItemCatalog.NameOf));
            if (c.noAcceptingContraband) black.Add(Loc.T("违禁品"));
            if (black.Count > 0) GUILayout.Label(Loc.T("拒收：") + Ui.Col(string.Join(Loc.T("、"), black), Ui.Bad), Ui.Value);
            var misc = new List<string>();
            if (c.alwaysRejectBadBargain) misc.Add(Loc.T("拒绝一切讲价"));
            if (c.staysAfterFailedBargain) misc.Add(Loc.T("讲价失败不走"));
            if (c.isRequireVariety) misc.Add(Loc.T("同类只买一次"));
            if (c.isMultiBuyDisabled) misc.Add(Loc.T("不批量买"));
            // 只列出偏离默认值、会影响你决策的特性（可逮捕/冷却 1 天等几乎人人都有，不再列出）
            if (!c.dismissable) misc.Add(Loc.T("不能打发"));
            if (c.chargesContrabandMarkup) misc.Add(Loc.T("接受违禁溢价"));
            if (c.clientImpatience != 0) misc.Add(Loc.T("不耐烦 ") + c.clientImpatience);
            if (!string.IsNullOrEmpty(c.attractedItemId)) misc.Add(Loc.T("被橱窗物品吸引：") + ItemCatalog.NameOf(c.attractedItemId));
            if (c.barterOffer != null) misc.Add(Loc.T("带有易物报价"));
            if (c.gunOrderData != null) misc.Add(Loc.T("枪械定制订单"));
            if (misc.Count > 0) GUILayout.Label(Ui.Col(string.Join(" · ", misc), Ui.Dim), Ui.Value);
            extraButtons?.Invoke();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        /// <summary>物品卡片：图标 + 真相列表 + 操作按钮。</summary>
        public static void ItemCard(GameItem it, bool actions = true, string extra = null)
        {
            if (it == null) return;
            var lines = ItemTruth.Analyze(it, expandedItems.Contains(it.uniqueId));
            GUILayout.BeginHorizontal(Ui.Section);
            Ui.DrawSprite(ItemSprite(it), 48, 48);
            GUILayout.Space(6);
            GUILayout.BeginVertical();
            GUILayout.BeginHorizontal();
            GUILayout.Label(Ui.B(it.name) + (it.unitCount > 1 ? " ×" + it.unitCount : "") + "  " + Ui.Col(it.identifier, Ui.Dim) + (extra != null ? "  " + extra : ""), Ui.Value);
            GUILayout.FlexibleSpace();
            bool ex = expandedItems.Contains(it.uniqueId);
            if (GUILayout.Button(ex ? Loc.T("收起") : Loc.T("详细"), Ui.ButtonSmall, GUILayout.Width(48))) { if (ex) expandedItems.Remove(it.uniqueId); else expandedItems.Add(it.uniqueId); }
            GUILayout.EndHorizontal();
            // 一句话结论：先告诉你这件东西有没有问题、是哪几种，细节在下面
            string summary = Issues.Summary(it);
            GUILayout.Label(summary ?? Ui.Col(Loc.T("✓ 没有发现问题"), Ui.Good), Ui.Value);
            foreach (var l in lines)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(l.Issue != null ? Ui.Col(l.Label, l.Color) : l.Label, l.Issue != null ? Ui.Value : Ui.LabelDim, GUILayout.Width(96));
                GUILayout.Label(l.Issue != null ? l.Value : Ui.Col(l.Value, l.Color), Ui.Value);
                if (l.Issue != null) Ui.Hint(l.Issue.Def.Name, Loc.T("判定：") + l.Issue.Def.How + Loc.T("\n后果：") + l.Issue.Def.Effect + Loc.T("\n建议：") + l.Issue.Def.Todo);
                GUILayout.EndHorizontal();
            }
            ReqLines(it, ex);
            if (ex) RawTags(it);
            if (actions) ItemActions(it);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        /// <summary>需求提示：开锁/维修/供电等，所需物品是否持有，管理员一键解决；展开时列出可作用工具与本物品的用途。</summary>
        public static void ReqLines(GameItem it, bool expanded)
        {
            foreach (var r in Requirements.Analyze(it))
            {
                GUILayout.BeginVertical(Ui.PanelDark);
                GUILayout.Label(Ui.Col(r.Title, r.Blocking ? Ui.Bad : Ui.Info), Ui.Value);
                if (r.Needs.Count > 0) GUILayout.Label(Loc.T("需要：") + string.Join("  /  ", r.Needs.Select(Requirements.NeedText)), Ui.Value);
                if (!string.IsNullOrEmpty(r.Detail)) GUILayout.Label(r.Detail, Ui.LabelSmall);
                GUILayout.BeginHorizontal();
                foreach (string need in r.Needs.Where(n => Requirements.OwnedCount(n) == 0).Distinct())
                {
                    string nid = need;
                    if (GUILayout.Button(Loc.T("获取 ") + ItemCatalog.NameOf(nid), Ui.ButtonSmall)) Safe.Run(Loc.T("生成 ") + nid, () => Game.Give(ItemCatalog.Spawn(nid, 1), Game.Target.Inventory));
                    Ui.Hint(Loc.T("获取所需物品"), Loc.T("直接生成一件 ") + ItemCatalog.NameOf(nid) + Loc.T(" 到主背包。"));
                }
                if (r.Fix != null && GUILayout.Button(r.FixLabel ?? Loc.T("一键解决"), Ui.ButtonPrimary)) { var fx = r.Fix; Safe.Run(r.FixLabel, () => { fx(); Log.Add(r.FixLabel + Loc.T("：") + it.name); }); }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }
            if (!expanded) return;
            var usable = Requirements.UsableOn(it);
            if (usable.Count > 0)
            {
                GUILayout.Label(Ui.Col(Loc.T("能用在它上面的物品："), Ui.Dim), Ui.Value);
                foreach (var u in usable)
                    GUILayout.Label("  • " + (u.Have ? Ui.Col(u.Name, Ui.Good) + Loc.T("（已持有）") : u.Name + Ui.Col(Loc.T("（未持有）"), Ui.Dim)) + (u.Effect != null ? "  — " + u.Effect : ""), Ui.Value);
                if (!ItemCatalog.Built) Ui.Note(Loc.T("（尚未建立物品目录，只列出了你已持有的物品）"));
            }
            var targets = Requirements.TargetsOf(it);
            if (targets.Count > 0)
                GUILayout.Label(Ui.Col(Loc.T("它可以用在你的这些物品上："), Ui.Dim) + string.Join(Loc.T("、"), targets.Take(20).Select(x => x.name)) + (targets.Count > 20 ? Loc.T(" …共 ") + targets.Count + Loc.T(" 件") : "") + (Requirements.ToolEffect(it.identifier) != null ? Loc.T("\n  作用：") + Requirements.ToolEffect(it.identifier) : ""), Ui.Value);
        }

        /// <summary>问题图例与判定规则：标记字、名字、怎么判定、后果、建议；toggles=true 时每行带显示开关。</summary>
        public static void IssueLegend(bool toggles)
        {
            foreach (var d in Issues.Defs)
            {
                GUILayout.BeginHorizontal(Ui.Panel);
                if (toggles) { d.Show.Set(Ui.Check(d.Show, "", GUILayout.Width(20))); Ui.Hint(d.Name, Loc.T("勾选 = 在格子上显示「") + d.Mark + Loc.T("」标记")); }
                GUILayout.Label(Ui.B(Ui.Col("[" + d.Mark + "]", d.Color)) + " " + Ui.Col(d.Name, d.Color) + (d.Bad ? "" : Ui.Col(Loc.T("（好事）"), Ui.Good)), Ui.Value, GUILayout.Width(130));
                GUILayout.BeginVertical();
                GUILayout.Label(Ui.Col(Loc.T("判定："), Ui.Dim) + d.How, Ui.Value);
                GUILayout.Label(Ui.Col(Loc.T("后果："), Ui.Dim) + d.Effect, Ui.Value);
                GUILayout.Label(Ui.Col(Loc.T("建议："), Ui.Dim) + d.Todo, Ui.Value);
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
            }
        }

        static void RawTags(GameItem it)
        {
            try
            {
                var parts = new List<string>();
                foreach (var kv in it.state.dict)
                {
                    if (kv.Value == null || !kv.Value.IsEnabled()) continue;
                    TagState t = kv.Value;
                    string v = !string.IsNullOrEmpty(t.valueString) ? "\"" + t.valueString + "\"" : t.valueInt != 0 ? t.valueInt.ToString() : t.valueDouble != 0 ? t.valueDouble.ToString("0.##") : t.valueFloat != 0 ? t.valueFloat.ToString("0.##") : t.valueLong != 0 ? t.valueLong.ToString() : "";
                    parts.Add(kv.Key + (v.Length > 0 ? "=" + v : ""));
                }
                GUILayout.Label(Ui.Col(Loc.T("全部标签："), Ui.Dim) + string.Join("  ", parts), Ui.Mono);
                Ui.Hint(Loc.T("原始标签"), Loc.T("物品内部的全部状态标签（TagSystem）。名字通常能看出含义，例如 STOLEN_TAG=赃物、CONTRABAND=违禁品。"));
            }
            catch { }
        }

        public static void ItemActions(GameItem it)
        {
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("揭露全部特征"), Loc.T("让该物品所有隐藏特征立即揭露（等于用工具检查过），价格会按真实情况更新。"), Ui.ButtonSmall))
                Safe.Run(Loc.T("揭露特征"), () => { foreach (var f in it.itemFeatures.ToList()) if (!f.IsExposed() && f.CanExposeFeature()) f.ExposeFeature(true); });
            if (StolenHelper.IsStolenItem(it) && Ui.Btn(Loc.T("洗白赃物"), Loc.T("移除赃物标签：不再是赃物，安保到店检查柜台/展示柜时不会再认出它。"), Ui.ButtonSmall))
                Safe.Run(Loc.T("洗白"), () => { it.DisableTag("STOLEN_TAG"); it.DisableTag("STOLEN_VALUE_INT"); Log.Add(Loc.T("洗白 ") + it.name); });
            bool owned = GeneralHelper.IsItemOwned(it);
            if (Ui.Btn(owned ? Loc.T("设为非我所有") : Loc.T("设为我的"), Loc.T("切换物品归属。设为'我的'后可以直接卖掉/使用（例如把顾客放在柜台上的东西归你）。"), Ui.ButtonSmall))
                Safe.Run(Loc.T("归属"), () => GeneralHelper.SetItemOwned(it, !owned));
            if (Ui.Btn(Loc.T("复制一件"), Loc.T("生成一件同 ID 的全新物品到背包（新物品状态随机，不复制隐藏属性）。"), Ui.ButtonSmall))
                Safe.Run(Loc.T("复制"), () => Game.Give(ItemCatalog.Spawn(it.identifier, 1), Game.Target.Inventory));
            if (Ui.Btn(Loc.T("价值×2"), Loc.T("把单件价值翻倍。"), Ui.ButtonSmall)) Safe.Run(Loc.T("改价"), () => it.SetValue(Math.Max(1, it.unitValue * 2)));
            if (Ui.Btn(Loc.T("价值÷2"), Loc.T("把单件价值减半。"), Ui.ButtonSmall)) Safe.Run(Loc.T("改价"), () => it.SetValue(Math.Max(1, it.unitValue / 2)));
            if (Ui.Btn(Loc.T("关系"), Loc.T("查看该物品的配方关系、所需工具、会买它的顾客类型。"), Ui.ButtonSmall)) { TabRelations.Select(it); AdminHost.GoTo(4); }
            if (Ui.Btn(Loc.T("删除"), Loc.T("立即销毁该物品（不可撤销）。"), Ui.ButtonDanger)) Safe.Run(Loc.T("删除"), () => { it.CloseContentWindow(true); it.Destroy(); });
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        public static string Search(string key, string value, string placeholder)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("🔍", Ui.Label, GUILayout.Width(22));
            string v = Ui.TextInput(key, value, GUILayout.MinWidth(260));
            Ui.Hint(Loc.T("搜索"), placeholder);
            if (!string.IsNullOrEmpty(v) && GUILayout.Button(Loc.T("清空"), Ui.ButtonSmall, GUILayout.Width(44))) v = "";
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            return v;
        }

        public static void Pager(ref int page, int total, int perPage)
        {
            int pages = Math.Max(1, (total + perPage - 1) / perPage);
            page = Mathf.Clamp(page, 0, pages - 1);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("◀", Ui.ButtonSmall, GUILayout.Width(30))) page = Math.Max(0, page - 1);
            GUILayout.Label(Loc.En ? "Page " + (page + 1) + "/" + pages + " (" + total + " entries)" : "第 " + (page + 1) + "/" + pages + " 页（共 " + total + " 项）", Ui.LabelDim);
            if (GUILayout.Button("▶", Ui.ButtonSmall, GUILayout.Width(30))) page = Math.Min(pages - 1, page + 1);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
    }
}
