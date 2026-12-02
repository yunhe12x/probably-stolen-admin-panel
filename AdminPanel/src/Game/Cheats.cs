using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>所有开关与持续生效的修改（每帧/定时执行）。</summary>
    public static class Cheats
    {
        // ---- 局内 ----
        public static readonly Flag TruthTooltip = new Flag("truth_tooltip", Loc.T("物品提示里显示真相"), Loc.T("鼠标悬停任何物品时，在游戏原生提示框底部追加【上帝视角】：真伪、赃物、违禁、未揭露特征、彩票/刮刮乐结果、鉴定正确值。"), true);
        public static readonly Flag ReqTooltip = new Flag("req_tooltip", Loc.T("物品提示里显示需求"), Loc.T("鼠标悬停物品时追加【需求提示】：开锁需要哪张门禁卡、损坏机器还剩几颗螺丝/电线/焊点、反应堆完整度、机器缺电等，并标出你是否持有所需物品。"), true);
        public static readonly Flag CashFloor = new Flag("cash_floor", Loc.T("资金下限保护"), Loc.T("资金低于设定值时自动补到该值（不影响赚钱）。"));
        public static int CashFloorValue = Settings.GetInt("cash_floor_value", 5000);
        public static readonly Flag NoEvidence = new Flag("no_evidence", Loc.T("安保证据恒为 0"), Loc.T("每帧把安保证据等级清零 → 不会被派警官、不会判刑。罪行记录仍存在。"));
        public static readonly Flag NoInspection = new Flag("no_inspection", Loc.T("安保检查无限推迟"), Loc.T("每帧把'距下次检查天数'设为 99 → 检查员不会上门。"));
        public static readonly Flag NoRent = new Flag("no_rent", Loc.T("永不交房租"), Loc.T("每帧把'距交租天数'维持在 7 以上 → 房东不会来收租。"));
        public static readonly Flag InfiniteBudget = new Flag("inf_budget", Loc.T("顾客预算无限"), Loc.T("当前顾客若有预算限制，每帧把预算补到 999999 → 能买下所有你卖的东西。"));
        public static readonly Flag AlwaysBargain = new Flag("always_bargain", Loc.T("讲价/勒索必定成功"), Loc.T("在你点击加价、压价、勒索按钮的瞬间临时 +1000 交易机加成，使成功率 ≥100%。例外（游戏机制，开关无效）：改造人拒绝一切加价压价；勒索非通缉犯、威胁非改造人必定失败。"));
        public static readonly Flag BargainTruth = new Flag("bargain_truth", Loc.T("讲价面板显示真实成功率"), Loc.T("原版讲价面板不看顾客真实身份：「威胁改造人」永远显示 100%，对方不是改造人时必定失败（−7~−10 声望，50% 当场离开）；对非通缉犯「勒索」也显示 60%+，同样必定失败。开启后面板显示的数字按真实身份计算，并在按钮提示里写明后果。"), true);
        public static readonly Flag NeverRecognized = new Flag("never_recognized", Loc.T("赃物永不被认出"), Loc.T("赃物被检视时的'被认出'判定永远失败。"));
        public static readonly Flag NoWound = new Flag("no_wound", Loc.T("伤势自动痊愈"), Loc.T("每帧把伤势清零并稳定。"));
        public static readonly Flag NoAug = new Flag("no_aug", Loc.T("改造人威胁恒为 0"), Loc.T("每帧把 Aug 威胁度清零。"));
        public static readonly Flag NoGarbage = new Flag("no_garbage", Loc.T("店铺永远干净"), Loc.T("每帧把垃圾等级清零。"));
        public static readonly Flag ScratchJackpot = new Flag("scratch_jackpot", Loc.T("刮刮乐必中头奖"), Loc.T("新生成的刮刮乐三个符号全部为★特殊符号（全刮开奖 350）。只影响之后生成的票。"));
        public static int LotteryRigMode = Settings.GetInt("lottery_rig", 0); // 0 关 1 头奖给持有的第一张票 2 指定号码
        public static string LotteryRigNumber = Settings.GetString("lottery_rig_number", "1 2 3 4 5 6");

        // ---- 局外 / 开局 ----
        public static int BonusPerkPoints = Settings.GetInt("bonus_perk_points", 0);
        public static int BonusPerkSlots = Settings.GetInt("bonus_perk_slots", 0);
        public static readonly Flag IgnorePerkConflicts = new Flag("ignore_perk_conflicts", Loc.T("忽略开局特性互斥"), Loc.T("允许同时选择互相冲突的开局特性（游戏内部仍按各自效果生效，可能出现奇怪组合）。"));
        public static readonly Flag UnlockFirstRunPerks = new Flag("unlock_first_run", Loc.T("首局也可自选特性"), Loc.T("原版第一局不能选择开局特性（totalRunCount=0 时锁定）。开启后首局也能选。"));
        public static int StartBonusCash = Settings.GetInt("start_bonus_cash", 0);
        public static int StartBonusFavor = Settings.GetInt("start_bonus_favor", 0);
        public static string StartBonusItems = Settings.GetString("start_bonus_items", "");
        public static readonly Flag ApplyDifficultyOverrides = new Flag("apply_diff_overrides", Loc.T("自动应用自定义难度规则"), Loc.T("每次开新局/读档时把你在「难度规则」页保存的覆盖值写入当前难度。"), false);

        // 容器尺寸覆盖：物品 ID 或店铺容器键（@main、@showcase…）-> (w,h)
        public static readonly Dictionary<string, Vector2Int> ContainerOverrides = new Dictionary<string, Vector2Int>();

        static float slowTimer;

        public static void LoadPersisted()
        {
            ContainerOverrides.Clear();
            foreach (string part in Settings.GetString("container_overrides", "").Split(';'))
            {
                string[] p = part.Split('=');
                if (p.Length != 2) continue;
                string[] wh = p[1].Split('x');
                if (wh.Length == 2 && int.TryParse(wh[0], out int w) && int.TryParse(wh[1], out int h)) ContainerOverrides[p[0]] = new Vector2Int(w, h);
            }
            // 旧版本单独保存的主背包尺寸 → 迁移为 @main
            int mw = Settings.GetInt("main_inv_w", 0), mh = Settings.GetInt("main_inv_h", 0);
            if (mw > 0 && mh > 0 && !ContainerOverrides.ContainsKey("@main")) ContainerOverrides["@main"] = new Vector2Int(mw, mh);
            int ow = Settings.GetInt("main_inv_orig_w", 0), oh = Settings.GetInt("main_inv_orig_h", 0);
            if (ow > 0 && Settings.GetInt("orig.@main.w", 0) == 0) { Settings.SetInt("orig.@main.w", ow); Settings.SetInt("orig.@main.h", oh); }
            Settings.SetInt("main_inv_w", 0); Settings.SetInt("main_inv_h", 0);
        }

        public static void SaveContainerOverrides()
        {
            Settings.SetString("container_overrides", string.Join(";", ContainerOverrides.Select(kv => kv.Key + "=" + kv.Value.x + "x" + kv.Value.y)));
            Settings.Save();
        }

        public static void SaveNumbers()
        {
            Settings.SetInt("cash_floor_value", CashFloorValue);
            Settings.SetInt("lottery_rig", LotteryRigMode); Settings.SetString("lottery_rig_number", LotteryRigNumber);
            Settings.SetInt("bonus_perk_points", BonusPerkPoints); Settings.SetInt("bonus_perk_slots", BonusPerkSlots);
            Settings.SetInt("start_bonus_cash", StartBonusCash); Settings.SetInt("start_bonus_favor", StartBonusFavor);
            Settings.SetString("start_bonus_items", StartBonusItems);
            Settings.Save();
        }

        /// <summary>每帧执行（LateUpdate）。</summary>
        public static void Tick()
        {
            if (!Game.InRun) return;
            PlayerStore s = PlayerStore.Instance;
            try
            {
                if (CashFloor && s.playerCash < CashFloorValue) s.playerCash = CashFloorValue;
                if (NoEvidence && s.secData != null) s.secData.evidenceLevel = 0;
                if (NoInspection && s.storeClientManager != null && s.storeClientManager.dayUntilInspection < 99) s.storeClientManager.dayUntilInspection = 99;
                if (NoRent && s.dayUntilRent < 7) s.dayUntilRent = 7;
                if (NoWound && s.healthData != null) { s.healthData.woundState = 0; s.healthData.isWoundStable = true; s.healthData.isWoundedFresh = false; }
                if (NoAug) s.augPresence = 0;
                if (NoGarbage) s.garbageLevel = 0;
                if (InfiniteBudget)
                {
                    StoreClient c = Game.CurrentClient;
                    if (c != null && c.useClientBudget && c.GetBudget() < 999999) c.OverrideBudget(999999);
                }
            }
            catch { }

            slowTimer += Time.unscaledDeltaTime;
            if (slowTimer > 2f) { slowTimer = 0; ApplyContainerOverrides(); }
        }

        public static void ApplyContainerOverrides()
        {
            if (!Game.InRun) { ScrollGrid.Clear(); return; }
            try
            {
                // 店铺固定容器（主背包、展示柜、柜台、档案夹、垃圾桶……）
                foreach (var st in StationGrids)
                {
                    GameGridInventory g = Safe.Get(st.Get);
                    if (g?.inventoryShape == null) continue;
                    ApplyOne(st.Key, g, () => StationOriginal(st.Key, g));
                }
                // 你拥有的容器（按物品 ID）
                foreach (GameItem it in Game.OwnedItems())
                {
                    if (it == null || !(it.contentWindow?.childElement is GameGridInventory g) || g.inventoryShape == null) continue;
                    string id = it.identifier;
                    ApplyOne(id, g, () => VanillaSize(id));
                }
            }
            catch (Exception e) { Log.Error(Loc.T("应用容器尺寸"), e); ContainerOverrides.Clear(); }
        }

        /// <summary>每个容器键的最近一次套用结果（给尺寸页显示）；没有问题时不在表里。</summary>
        public static readonly Dictionary<string, string> ContainerStatus = new Dictionary<string, string>();

        /// <summary>
        /// 对一个格子套用（或撤销）尺寸覆盖；放大后按原尺寸滚动显示。
        /// 永远不会把格子缩到比里面的物品还小：放不下时保持当前尺寸并在 ContainerStatus 里说明。
        /// </summary>
        static void ApplyOne(string key, GameGridInventory g, Func<Vector2Int> original)
        {
            bool overridden = ContainerOverrides.TryGetValue(key, out Vector2Int sz);
            if (!overridden && !appliedIds.Contains(key)) return;
            if (!IsRect(g)) { if (overridden && skippedShapes.Add(key)) Log.Add(Loc.T("「") + key + Loc.T("」是异形格子，改尺寸会破坏形状，已跳过")); return; }
            Vector2Int van = original();
            Vector2Int target = overridden ? sz : van;
            if (target.x <= 0 || target.y <= 0) return;
            if (overridden) MarkApplied(key);

            int w = g.inventoryShape.width, h = g.inventoryShape.height;
            if (w != target.x || h != target.y)
            {
                bool shrinking = target.x < w || target.y < h;
                if (shrinking && !Fits(g, target))
                {
                    ContainerStatus[key] = Loc.T("里面有物品超出 ") + target.x + "×" + target.y + Loc.T(" 的范围，暂时保持 ") + w + "×" + h + Loc.T("。把这些物品挪走，或点「强制还原」。");
                    ScrollGrid.Set(g, van.x, van.y); // 仍然比原版大，继续滚动显示，不撑大窗口
                    return;
                }
                g.SetShape(target.x, target.y);
                g.handler?.FindParentWindow()?.Validate();
            }
            ContainerStatus.Remove(key);
            if (overridden) ScrollGrid.Set(g, van.x, van.y);
            else
            {
                ScrollGrid.Remove(g);
                UnmarkApplied(key); // 已经回到原版，以后不必再管
            }
        }

        /// <summary>立即还原到原版尺寸；返回结果说明（成功时为 null）。</summary>
        public static string RevertNow(string key)
        {
            ContainerOverrides.Remove(key);
            SaveContainerOverrides();
            MarkApplied(key); // 确保下面这次套用会处理它
            ApplyContainerOverrides();
            return ContainerStatus.TryGetValue(key, out string s) ? s : null;
        }

        /// <summary>立即套用新尺寸；返回结果说明（成功时为 null）。</summary>
        public static string SetNow(string key, Vector2Int size)
        {
            ContainerOverrides[key] = size;
            SaveContainerOverrides();
            ApplyContainerOverrides();
            return ContainerStatus.TryGetValue(key, out string s) ? s : null;
        }

        /// <summary>
        /// 强制缩回原版：把超出原版范围的物品先拿出来，缩小后优先放回同一个格子的空位，
        /// 放不下的放进主背包，主背包也满了就放到前柜台（不会丢失物品）。
        /// </summary>
        public static string ForceRevert(string key)
        {
            int moved = 0, toMain = 0;
            foreach (var (g, van) in GridsOf(key))
            {
                if (van.x <= 0 || !IsRect(g)) continue;
                var outside = g.childItems.Where(c => c.modifiedShape.maxX >= van.x || c.modifiedShape.maxY >= van.y).ToList();
                foreach (var c in outside) g.Expel(c);
                g.SetShape(van.x, van.y);
                ScrollGrid.Remove(g);
                g.handler?.FindParentWindow()?.Validate();
                foreach (var c in outside)
                {
                    moved++;
                    if (GraphUtils.TryAcceptAll(g, c) > 0) continue;
                    toMain++;
                    if (GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, c) <= 0) Game.Give(c, Game.Target.FrontCounter, GeneralHelper.IsItemOwned(c));
                }
            }
            ContainerOverrides.Remove(key); SaveContainerOverrides();
            ContainerStatus.Remove(key); UnmarkApplied(key);
            return moved == 0 ? Loc.T("已还原") : Loc.T("已还原：挪动了 ") + moved + Loc.T(" 件物品") + (toMain > 0 ? Loc.T("，其中 ") + toMain + Loc.T(" 件放不回原箱子，已移到主背包（或前柜台）") : "");
        }

        /// <summary>某个键对应的所有格子及其原版尺寸（店铺容器一个；物品容器为你拥有的同种全部）。</summary>
        static IEnumerable<(GameGridInventory, Vector2Int)> GridsOf(string key)
        {
            var st = StationGrids.FirstOrDefault(s => s.Key == key);
            if (st != null)
            {
                GameGridInventory g = Safe.Get(st.Get);
                if (g?.inventoryShape != null) yield return (g, StationOriginal(key, g));
                yield break;
            }
            Vector2Int van = VanillaSize(key);
            foreach (GameItem it in Game.OwnedItems())
                if (it?.identifier == key && it.contentWindow?.childElement is GameGridInventory gg && gg.inventoryShape != null) yield return (gg, van);
        }

        static void MarkApplied(string key) { if (appliedIds.Add(key)) SaveApplied(); }
        static void UnmarkApplied(string key) { if (appliedIds.Remove(key)) SaveApplied(); }
        static void SaveApplied() { Settings.SetString("container_applied", string.Join(";", appliedIds)); Settings.Save(); }

        /// <summary>店铺固定容器的原始尺寸：第一次修改前记下（存档在设置里，跨局有效）。</summary>
        static Vector2Int StationOriginal(string key, GameGridInventory g)
        {
            int w = Settings.GetInt("orig." + key + ".w", 0), h = Settings.GetInt("orig." + key + ".h", 0);
            if (w > 0 && h > 0) return new Vector2Int(w, h);
            w = g.inventoryShape.width; h = g.inventoryShape.height;
            Settings.SetInt("orig." + key + ".w", w); Settings.SetInt("orig." + key + ".h", h); Settings.Save();
            return new Vector2Int(w, h);
        }

        public static Vector2Int? KnownStationOriginal(string key)
        {
            int w = Settings.GetInt("orig." + key + ".w", 0), h = Settings.GetInt("orig." + key + ".h", 0);
            return w > 0 && h > 0 ? new Vector2Int(w, h) : (Vector2Int?)null;
        }

        /// <summary>矩形格子（非异形背包）。</summary>
        public static bool IsRect(GameGridInventory g)
        {
            try
            {
                var s = g.inventoryShape;
                for (int y = 0; y < s.height; y++) for (int x = 0; x < s.width; x++) if (s.GetLocal(x, y) != 0) return false;
                return true;
            }
            catch { return false; }
        }

        static readonly HashSet<string> skippedShapes = new HashSet<string>();

        public class StationGrid { public string Key, Name, Hint; public Func<GameGridInventory> Get; }

        /// <summary>店里固定存在、不属于任何物品的格子容器。</summary>
        public static readonly List<StationGrid> StationGrids = new List<StationGrid>
        {
            new StationGrid { Key = "@main", Name = Loc.T("主背包"), Hint = Loc.T("你的随身主背包。"), Get = () => EmporiumEntry.Instance.invElement },
            new StationGrid { Key = "@showcase", Name = Loc.T("展示柜"), Hint = Loc.T("店里的展示柜：放进去的物品会吸引特定顾客、可能被安保检查。"), Get = () => EmporiumEntry.Instance.showcaseElement },
            new StationGrid { Key = "@front", Name = Loc.T("前柜台（顾客侧）"), Hint = Loc.T("顾客把要卖的货放在这里，你把要卖给他的货也放在这里。"), Get = () => EmporiumEntry.Instance.frontInvinvElement },
            new StationGrid { Key = "@back", Name = Loc.T("后柜台（我方侧）"), Hint = Loc.T("柜台靠你这一侧，放在这里的东西算作「称重区」。"), Get = () => EmporiumEntry.Instance.backInvinvElement },
            new StationGrid { Key = "@bazar", Name = Loc.T("左侧摊位"), Hint = Loc.T("店铺左侧的摆摊格子（bazar）。"), Get = () => EmporiumEntry.Instance.bazarLeftinvElement },
            new StationGrid { Key = "@dossier", Name = Loc.T("档案夹"), Hint = Loc.T("存放文件、彩票单、放大镜、标签机等的档案夹。"), Get = () => EmporiumEntry.Instance.dossier?.contentWindow?.childElement as GameGridInventory },
            new StationGrid { Key = "@trashcan", Name = Loc.T("垃圾桶"), Hint = Loc.T("店里的垃圾桶。"), Get = () => EmporiumEntry.Instance.trashcanInvElement },
            new StationGrid { Key = "@hireling", Name = Loc.T("雇员背包"), Hint = Loc.T("雇员携带物品的格子。"), Get = () => EmporiumEntry.Instance.hirelingInv },
        };

        // 改过尺寸的容器键（持久保存：重启后删除覆盖也能缩回原版）
        static readonly HashSet<string> appliedIds = new HashSet<string>(Settings.GetString("container_applied", "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
        static readonly Dictionary<string, Vector2Int> vanillaSizes = new Dictionary<string, Vector2Int>();

        /// <summary>容器的原版格数：优先用物品目录，否则临时创建一个样本读取后销毁。</summary>
        public static Vector2Int VanillaSize(string id)
        {
            if (vanillaSizes.TryGetValue(id, out Vector2Int v)) return v;
            v = Vector2Int.zero;
            if (ItemCatalog.ById.TryGetValue(id, out ItemInfo info) && info.ContainerW > 0) v = new Vector2Int(info.ContainerW, info.ContainerH);
            else
            {
                GameItem probe = null;
                try
                {
                    probe = DirectoryMaster.Create<GameItem>(id);
                    if (probe?.contentWindow?.childElement is GameGridInventory pg && pg.inventoryShape != null) v = new Vector2Int(pg.inventoryShape.width, pg.inventoryShape.height);
                }
                catch { }
                finally
                {
                    if (probe != null) try { foreach (GameItem c in GraphUtils.FindAllChildrenType<GameItem>(probe)) c.Destroy(); probe.Destroy(); } catch { }
                }
            }
            vanillaSizes[id] = v;
            return v;
        }

        static bool Fits(GameGridInventory g, Vector2Int size)
        {
            foreach (GameItem c in g.childItems)
                if (c.modifiedShape.maxX >= size.x || c.modifiedShape.maxY >= size.y) return false;
            return true;
        }

        public static void OnNewGameStarted(string scenario)
        {
            Safe.Run(Loc.T("开局奖励"), () =>
            {
                if (StartBonusCash != 0) PlayerStore.Instance.ModCash(StartBonusCash, false);
                if (StartBonusFavor != 0) PlayerStore.Instance.wildFavor += StartBonusFavor;
                foreach (string entry in (StartBonusItems ?? "").Split(new[] { ',', '，', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] p = entry.Trim().Split('*', 'x', '×');
                    string id = p[0].Trim(); int n = 1;
                    if (p.Length > 1) int.TryParse(p[1].Trim(), out n);
                    for (int i = 0; i < Math.Max(1, n); i++) { GameItem g = ItemCatalog.Spawn(id, 1); if (g != null) Game.Give(g, Game.Target.Inventory); }
                }
                if (StartBonusCash != 0 || StartBonusFavor != 0 || !string.IsNullOrEmpty(StartBonusItems)) Log.Add(Loc.T("已发放开局奖励"));
            });
            if (ApplyDifficultyOverrides) DifficultyOverrides.Apply();
        }

        public static void OnGameLoaded()
        {
            if (ApplyDifficultyOverrides) DifficultyOverrides.Apply();
            ApplyContainerOverrides();
        }
    }

    /// <summary>难度规则覆盖：持久保存用户在难度页修改过的字段，开局/读档自动写回。</summary>
    public static class DifficultyOverrides
    {
        public static Dictionary<string, string> Values = new Dictionary<string, string>();

        public static void Load()
        {
            Values.Clear();
            foreach (string part in Settings.GetString("difficulty_overrides", "").Split(';'))
            {
                int i = part.IndexOf('=');
                if (i > 0) Values[part.Substring(0, i)] = part.Substring(i + 1);
            }
        }

        public static void Save() { Settings.SetString("difficulty_overrides", string.Join(";", Values.Select(kv => kv.Key + "=" + kv.Value))); Settings.Save(); }

        public static void Apply()
        {
            DifficultyRules r = Safe.Get(() => Difficulty.Rules);
            if (r == null || Values.Count == 0) return;
            foreach (var f in typeof(DifficultyRules).GetFields())
            {
                if (!Values.TryGetValue(f.Name, out string v)) continue;
                try
                {
                    if (f.FieldType == typeof(int)) f.SetValue(r, int.Parse(v, CultureInfo.InvariantCulture));
                    else if (f.FieldType == typeof(float)) f.SetValue(r, float.Parse(v, CultureInfo.InvariantCulture));
                    else if (f.FieldType == typeof(bool)) f.SetValue(r, bool.Parse(v));
                }
                catch { }
            }
            Log.Add(Loc.T("已应用自定义难度规则（") + Values.Count + Loc.T(" 项）"));
        }
    }

    // ===================== Harmony 补丁 =====================

    [HarmonyPatch(typeof(NewGamePerksUI), "UsedPoints")]
    static class Patch_UsedPoints
    {
        static void Postfix(ref int __result) { __result -= Cheats.BonusPerkPoints; }
    }

    [HarmonyPatch(typeof(NewGamePerksUI), "MaxPerkCount")]
    static class Patch_MaxPerkCount
    {
        static void Postfix(ref int __result) { __result += Cheats.BonusPerkSlots; }
    }

    [HarmonyPatch(typeof(NewGamePerksUI), "LockedBy")]
    static class Patch_LockedBy
    {
        static void Postfix(ref StartingPerk __result) { if (Cheats.IgnorePerkConflicts) __result = null; }
    }

    [HarmonyPatch(typeof(NewGamePerksUI), "Open")]
    static class Patch_PerksOpen
    {
        static void Postfix(ref bool ___firstRun) { if (Cheats.UnlockFirstRunPerks) ___firstRun = false; }
    }

    // Open() 在第 91 行自行读取 totalRunCount 再调用 Rebuild()，所以要在 Rebuild 前清掉首局标记，格子才不会变灰
    [HarmonyPatch(typeof(NewGamePerksUI), "Rebuild")]
    static class Patch_PerksRebuild
    {
        static void Prefix(ref bool ___firstRun) { if (Cheats.UnlockFirstRunPerks) ___firstRun = false; }
    }

    [HarmonyPatch(typeof(NewGamePerksUI), "OnSlotClicked")]
    static class Patch_PerksClick
    {
        static void Prefix(ref bool ___firstRun) { if (Cheats.UnlockFirstRunPerks) ___firstRun = false; }
    }

    [HarmonyPatch(typeof(PerkUIController), "OpenUI")]
    static class Patch_PerkUIControllerOpen
    {
        static void Prefix(ref int ___maxPerkPoint) { ___maxPerkPoint = 3 + Cheats.BonusPerkPoints; }
    }

    [HarmonyPatch(typeof(LotteryHelper), "DrawWinningNumberWithLuck")]
    static class Patch_LotteryDraw
    {
        static void Postfix(List<GameItem> tickets, ref string __result)
        {
            try
            {
                if (Cheats.LotteryRigMode == 1 && tickets != null && tickets.Count > 0)
                {
                    string n = tickets[0].GetTagReadonly("LOTTERY_NUMBER_TAG").GetString();
                    if (!string.IsNullOrEmpty(n)) { __result = n; Log.Add(Loc.T("彩票已操纵：开出你的号码 ") + n); }
                }
                else if (Cheats.LotteryRigMode == 2 && !string.IsNullOrWhiteSpace(Cheats.LotteryRigNumber))
                {
                    string n = string.Join(" ", Cheats.LotteryRigNumber.Split(new[] { ' ', ',', '，' }, StringSplitOptions.RemoveEmptyEntries).Select(x => int.Parse(x).ToString()));
                    __result = n; Log.Add(Loc.T("彩票已操纵：开出指定号码 ") + n);
                }
            }
            catch (Exception e) { Log.Error(Loc.T("操纵彩票"), e); }
        }
    }

    [HarmonyPatch(typeof(ScratcherHelper), "SetRandomSymbols")]
    static class Patch_Scratch
    {
        static void Postfix(GameItem gameItem)
        {
            if (!Cheats.ScratchJackpot || gameItem == null) return;
            for (int i = 1; i <= 3; i++)
            {
                gameItem.ModifyTag("SCRATCHER_SYMBOL" + i, s => s.Enable().SetInt(1));
                gameItem.DisableTag("SCRATCHER_LUCK_INT" + i);
            }
        }
    }

    [HarmonyPatch(typeof(StolenHelper), "IsFound")]
    static class Patch_StolenFound
    {
        static bool Prefix(ref bool __result) { if (Cheats.NeverRecognized) { __result = false; return false; } return true; }
    }

    static class BargainBoost
    {
        public static int saved = int.MinValue;
        public static void Begin()
        {
            if (!Cheats.AlwaysBargain || !Game.InRun) return;
            saved = PlayerStore.Instance.dealMakerBargainBonus;
            PlayerStore.Instance.dealMakerBargainBonus = saved + 1000;
            StoreClient c = Game.CurrentClient;
            if (c != null) c.alwaysRejectBadBargain = false;
        }
        public static void End()
        {
            if (saved == int.MinValue) return;
            PlayerStore.Instance.dealMakerBargainBonus = saved; saved = int.MinValue;
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), "OfferMarkup")]
    static class Patch_OfferMarkup { static void Prefix() => BargainBoost.Begin(); static void Postfix() => BargainBoost.End(); }

    [HarmonyPatch(typeof(BargainUIManager), "DemandBuyingDiscount")]
    static class Patch_DemandDiscount { static void Prefix() => BargainBoost.Begin(); static void Postfix() => BargainBoost.End(); }

    [HarmonyPatch(typeof(BargainUIManager), "Blackmail")]
    static class Patch_Blackmail { static void Prefix() => BargainBoost.Begin(); static void Postfix() => BargainBoost.End(); }

    // 原版讲价面板的成功率不看顾客真实身份：威胁永远显示 100%（不是改造人时必定失败），
    // 勒索对无辜者也显示 60%+（必定失败），对改造人加价/压价也显示正常概率（改造人一律拒绝）。
    // 开启「讲价面板显示真实成功率」后按真实身份改写数字，并在提示里写明后果。
    [HarmonyPatch(typeof(BargainUIManager), "GetBargainSuccessChance")]
    static class Patch_BargainChance
    {
        static void Postfix(BargainType type, int percent, ref int __result)
        {
            if (!Cheats.BargainTruth) return;
            int real = Trade.RealChance(Game.CurrentClient, type, percent);
            if (real >= 0) __result = real;
        }
    }

    [HarmonyPatch(typeof(BargainUIManager), "GetBargainTooltip")]
    static class Patch_BargainTooltip
    {
        static void Postfix(BargainType type, int percent, ref string __result)
        {
            if (!Cheats.BargainTruth) return;
            string note = Trade.TruthNote(Game.CurrentClient, type);
            if (note != null) __result += "\n\n<color=#FFB060>◆ " + note + "</color>";
        }
    }
}
