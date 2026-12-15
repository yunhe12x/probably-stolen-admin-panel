using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdminPanel
{
    public class ReqLine
    {
        public string Title, Detail;
        public bool Blocking;            // true = 当前卡住（锁着/坏了/没电）
        public List<string> Needs = new List<string>();   // 所需物品 ID（用于显示是否持有）
        public Action Fix; public string FixLabel;        // 管理员一键解决
    }

    /// <summary>需求分析：开锁、维修、拆解、供电、升级需要什么，以及哪些工具可作用于该物品。</summary>
    public static class Requirements
    {
        // 来源：StoreClientList.lockToKeycard / lockToCryptoModule；LockHelper.CanOpenLock 中 COMMAND 卡可开任何锁
        static readonly Dictionary<string, string> lockKeycard = new Dictionary<string, string>
        { {"LOCK_ID_SEC","sec_keycard"},{"LOCK_ID_COMMAND","cmd_keycard"},{"LOCK_ID_MED","med_keycard"},{"LOCK_ID_ENG","eng_keycard"},{"LOCK_ID_SUP","sup_keycard"},{"LOCK_ID_SER","ser_keycard"},{"LOCK_ID_SCI","sci_keycard"} };
        static readonly Dictionary<string, string> lockCrypto = new Dictionary<string, string>
        { {"LOCK_ID_SEC","crypto_module_sec"},{"LOCK_ID_COMMAND","crypto_module_cmd"},{"LOCK_ID_MED","crypto_module_med"},{"LOCK_ID_ENG","crypto_module_eng"},{"LOCK_ID_SUP","crypto_module_sup"},{"LOCK_ID_SER","crypto_module_ser"} };
        static readonly Dictionary<string, string> lockNames = new Dictionary<string, string>
        { {"LOCK_ID_SEC",Loc.T("安保")},{"LOCK_ID_COMMAND",Loc.T("指挥部")},{"LOCK_ID_MED",Loc.T("医疗")},{"LOCK_ID_ENG",Loc.T("工程")},{"LOCK_ID_SUP",Loc.T("补给")},{"LOCK_ID_SER",Loc.T("服务")},{"LOCK_ID_SCI",Loc.T("科研")} };

        static readonly Dictionary<string, string> toolEffects = new Dictionary<string, string>
        {
            {"screwdriver",Loc.T("拧下螺丝 → 得到金属螺母（损坏机器价值 −33%）；拆解报废模块 → 电子元件+塑料+垃圾；拆解高级枪械")},
            {"wire_cutter",Loc.T("剪下电线 → 得到电线（损坏机器价值 −33%）；也可阉割活体动物")},
            {"welder",Loc.T("切割 → 得到废金属，并【摧毁】损坏机器；也可清理碎石堆")},
        };

        public static string ToolEffect(string id) => toolEffects.TryGetValue(id ?? "", out string s) ? s : null;

        // 持有数量缓存：IMGUI 每帧多次重绘，避免反复全量扫描
        static Dictionary<string, int> ownedCounts; static float ownedTime;
        public static int OwnedCount(string id)
        {
            if (ownedCounts == null || Time.realtimeSinceStartup - ownedTime > 1f)
            {
                ownedCounts = new Dictionary<string, int>(); ownedTime = Time.realtimeSinceStartup;
                try { foreach (GameItem i in Game.OwnedItems()) if (i?.identifier != null) { ownedCounts.TryGetValue(i.identifier, out int n); ownedCounts[i.identifier] = n + Math.Max(1, i.unitCount); } } catch { }
            }
            return ownedCounts.TryGetValue(id ?? "", out int v) ? v : 0;
        }

        public static IReadOnlyDictionary<string, string> LockKeycards => lockKeycard;
        public static IReadOnlyDictionary<string, string> LockCryptos => lockCrypto;
        public static string LockName(string id) => lockNames.TryGetValue(id ?? "", out string n) ? n : id;

        public static string NeedText(string id)
        {
            int n = OwnedCount(id);
            return ItemCatalog.NameOf(id) + (n > 0 ? Ui.Col(Loc.T("（持有 ") + n + Loc.T("）"), Ui.Good) : Ui.Col(Loc.T("（未持有）"), Ui.Bad));
        }

        public static List<ReqLine> Analyze(GameItem t)
        {
            var L = new List<ReqLine>();
            if (t == null) return L;
            Try(() => LockedCrate(t, L)); Try(() => Secured(t, L)); Try(() => Broken(t, L)); Try(() => Reactor(t, L));
            Try(() => Gun(t, L)); Try(() => Hull(t, L)); Try(() => RuinedModule(t, L)); Try(() => Debris(t, L));
            Try(() => Cage(t, L)); Try(() => Power(t, L)); Try(() => Salvage(t, L)); Try(() => Storage(t, L));
            return L;
        }

        static void Try(Action a) { try { a(); } catch { } }

        static void LockedCrate(GameItem t, List<ReqLine> L)
        {
            if (!t.IsTag("LOCKED_CONTAINER_TAG")) return;
            bool locked = t.GetTagReadonly("LOCK_STATUS").GetBool();
            string lockId = t.GetTagReadonly("LOCK_ID").GetString();
            string ln = lockNames.TryGetValue(lockId ?? "", out string n) ? n : lockId;
            var r = new ReqLine { Title = locked ? Loc.T("🔒 上锁的补给箱（") + ln + Loc.T("锁）") : Loc.T("🔓 补给箱（已打开）"), Blocking = locked };
            if (locked)
            {
                if (lockKeycard.TryGetValue(lockId ?? "", out string kc)) r.Needs.Add(kc);
                if (lockId != "LOCK_ID_COMMAND") r.Needs.Add("cmd_keycard");
                if (lockCrypto.TryGetValue(lockId ?? "", out string cm)) r.Needs.Add(cm);
                r.Detail = Loc.T("用对应门禁卡点击箱子即可开锁；指挥部门禁卡能开任何锁；也可以用对应的加密模块（在解序器等设备中破解）。开箱后箱子本身价值变为 15，赃物/违禁状态被清除。");
                r.Fix = () => LockHelper.UnlockContainer(t); r.FixLabel = Loc.T("强制开锁");
            }
            L.Add(r);
        }

        static void Secured(GameItem t, List<ReqLine> L)
        {
            if (!t.IsTag("LOCK_TYPE")) return;
            string type = t.GetTagReadonly("LOCK_TYPE").GetString();
            int diff = t.GetTagReadonly("LOCK_DIFFICULTY").GetInt();
            string company = t.GetTagReadonly("LOCK_COMPANY_ACCESS").GetString();
            var r = new ReqLine
            {
                Title = Loc.T("🔐 加固容器：") + (type == "LOCK_TYPE_ELECTRONIC" ? Loc.T("电子锁") : type == "LOCK_TYPE_MECHANICAL" ? Loc.T("机械锁") : type) + Loc.T("，难度 ") + diff + (string.IsNullOrEmpty(company) || company == "none" ? "" : Loc.T("，公司 ") + company),
                Blocking = true,
                Detail = Loc.T("开锁条件（SecuredContainerHelper.CanUnlock）：钥匙的解锁类型必须与锁类型相同，钥匙难度 ≥ ") + diff + Loc.T("；非破拆类钥匙还要求公司权限一致；有耐久的钥匙耐久不能为负。")
            };
            L.Add(r);
        }

        static void Broken(GameItem t, List<ReqLine> L)
        {
            if (!t.IsTag("BROKEN_MACHINE_TAG")) return;
            int screws = t.GetTagReadonly("BROKEN_MACHINE_SCREW_COUNT").GetInt();
            int wires = t.GetTagReadonly("BROKEN_MACHINE_WIRE_COUNT").GetInt();
            int welds = t.GetTagReadonly("BROKEN_MACHINE_WELD_COUNT").GetInt();
            var r = new ReqLine
            {
                Title = Loc.T("🔧 损坏的机器（不能运转）"),
                Blocking = true,
                Detail = Loc.T("游戏源码中损坏机器没有'修好'的途径，只能拆解回收或当作货物出售。剩余可拆：螺丝 ") + screws + Loc.T("（螺丝刀→金属螺母）、电线 ") + wires + Loc.T("（剪线钳→电线）、焊点 ") + welds + Loc.T("（焊枪→废金属，机器随之销毁）。机器里可能卡着能量信用和模块，拆之前先取出。螺丝刀/剪线钳各会让售价 −33%。")
            };
            if (screws > 0) r.Needs.Add("screwdriver");
            if (wires > 0) r.Needs.Add("wire_cutter");
            if (welds > 0) r.Needs.Add("welder");
            r.Fix = () =>
            {
                t.DisableTag("BROKEN_MACHINE_TAG");
                Log.Add(Loc.T("已移除损坏标记：") + t.name + Loc.T("（存档重载后机器按正常机器加载）"));
            };
            r.FixLabel = Loc.T("移除损坏标记（管理员修复）");
            L.Add(r);
        }

        static void Reactor(GameItem t, List<ReqLine> L)
        {
            if (!ReactorHelper.IsReactor(t)) return;
            int integ = ReactorHelper.GetIntegrity(t), max = ReactorHelper.GetMaxIntegrity(t), up = ReactorHelper.GetUpgrades(t);
            bool boom = Safe.Get(() => ReactorHelper.WillExplodeNextNight(t));
            var r = new ReqLine
            {
                Title = Loc.T("☢ 简易反应堆：完整度 ") + integ + "/" + max + Loc.T("，每晚衰减 ") + ReactorHelper.GetDecay(t) + Loc.T("，升级 ") + up + Loc.T("/18，每晚充能 ") + ReactorHelper.GetChargePerNight(t) + (boom ? Loc.T("  ⚠ 明晚会爆炸！") : ""),
                Blocking = boom || integ < 25,
                Detail = Loc.T("完整度 <25 时不供电，<50 报警。维修：废金属 +60，垃圾 +30（但最大完整度 −5）。升级：电子元件，每 5 级多充 1 格（最多 4）。核废料累积会造成伤害。")
            };
            if (integ < max) { r.Needs.Add("scrap_metal"); r.Needs.Add("junk"); }
            if (up < 18) r.Needs.Add("common_electronic");
            r.Fix = () => { t.ModifyTag(ReactorHelper.INTEGRITY_INT, s => s.Enable().SetInt(max)); }; r.FixLabel = Loc.T("完整度回满");
            L.Add(r);
        }

        static void Gun(GameItem t, List<ReqLine> L)
        {
            if (!GunHelper.CanRepair(t) && !GunHelper.IsServiceGun(t)) return;
            var r = new ReqLine { Title = Loc.T("🔫 枪械可维修"), Detail = Loc.T("用枪械零件（gun_part）作用于此枪进行维修。") + (GunHelper.IsServiceGun(t) ? Loc.T("这是一把公务枪，修复价值 ") + GunHelper.GetServiceRepairValue(t) + Loc.T("。") : "") + Loc.T(" 翻新成功率 ") + GunHelper.GetRefurbishChance(t) + Loc.T("%。") };
            r.Needs.Add("gun_part");
            L.Add(r);
        }

        static void Hull(GameItem t, List<ReqLine> L)
        {
            if (!t.IsTag(HullHelper.HULL_INTEGRITY_INT)) return;
            int miss = HullHelper.GetMissingHull(t);
            if (miss <= 0) return;
            L.Add(new ReqLine { Title = Loc.T("🛠 船体缺损 ") + miss, Blocking = false, Detail = Loc.T("需要装有'船体修复'系统/模块的飞船夜间自动修复，或使用船体修复类物品。"), Fix = () => HullHelper.RepairHull(t, miss), FixLabel = Loc.T("立即修满") });
        }

        static void RuinedModule(GameItem t, List<ReqLine> L)
        {
            if (t.identifier != "system_module_ruined") return;
            var r = new ReqLine { Title = Loc.T("💾 报废模块"), Detail = Loc.T("螺丝刀拆解 → 电子元件 + 3D 打印塑料 + 垃圾。") };
            r.Needs.Add("screwdriver");
            L.Add(r);
        }

        static void Debris(GameItem t, List<ReqLine> L)
        {
            if (!DebrisHelper.IsDebris(t)) return;
            int prog = Safe.Get(() => t.GetTagReadonly(DebrisHelper.DEBRIS_PROGRESS_INT).GetInt());
            string used = Safe.Get(() => t.GetTagReadonly(DebrisHelper.DEBRIS_TOOLS_USED_STRING).GetString(), "");
            L.Add(new ReqLine
            {
                Title = Loc.T("🪨 碎石堆（进度 ") + prog + Loc.T("）"),
                Blocking = true,
                Detail = Loc.T("用清理工具（焊枪、剪线钳等带清理能力的工具，每种工具只算一次，已用：") + (string.IsNullOrEmpty(used) ? Loc.T("无") : used) + Loc.T("）作用于碎石堆；休息堆需 ") + DebrisHelper.REST_NIGHTS + Loc.T(" 晚自然清理；服务堆可付费每晚清理。清理后可获得物品。")
            });
        }

        static void Cage(GameItem t, List<ReqLine> L)
        {
            if (!Safe.Get(() => AnimalCage.CanRepair(t))) return;
            var r = new ReqLine { Title = Loc.T("🐾 笼子损坏"), Blocking = true, Detail = Loc.T("用废金属作用于笼子修复。") };
            r.Needs.Add("scrap_metal");
            L.Add(r);
        }

        static void Power(GameItem t, List<ReqLine> L)
        {
            if (!(t.IsTag("machinery") || t.IsTag("machinery_drawn_power")) || t.IsTag("BROKEN_MACHINE_TAG")) return;
            if (MachineHelper.GetBatterySlot(t) == null) return;
            int use = Safe.Get(() => MachineryHelper.GetMachinePowerUsage(t));
            bool has = MachineHelper.HasBattery(t), can = MachineHelper.CanPower(t);
            if (can) return;
            var r = new ReqLine
            {
                Title = has ? Loc.T("⚡ 电源不足") : Loc.T("⚡ 没有电源"),
                Blocking = true,
                Detail = Loc.T("这台机器每次运行耗电 ") + use + Loc.T("。把能量信用（Energy Credit）或电池放进它的电源槽；电量需 ≥ 耗电量。也可以靠相邻的反应堆/超科技电池/变流器供电。")
            };
            r.Needs.Add("energy_credit");
            L.Add(r);
        }

        static void Salvage(GameItem t, List<ReqLine> L)
        {
            if (!t.IsTag(SalvageHelper.SALVAGABLE_ITEM_TAG)) return;
            L.Add(new ReqLine { Title = Loc.T("♻ 可回收拆解"), Detail = Loc.T("用回收工具（带 SALVAGE_TOOL_TAG 的工具，焊接质量越高越好）作用于它以拆出材料。") + (t.GetTagReadonly(SalvageHelper.DESTROY_AFTER_SALVAGE_BOOL).GetBool() ? Loc.T("拆解后物品销毁。") : "") });
        }

        static void Storage(GameItem t, List<ReqLine> L)
        {
            if (!StorageExpansionHelper.CanExpand(t)) return;
            var r = new ReqLine { Title = Loc.T("📦 储物舱可扩展（当前额外分页 ") + StorageExpansionHelper.GetExtraTabs(t) + Loc.T("，最多 4）"), Detail = Loc.T("用储物舱扩展套件作用于它，增加分页。也可以在「容器尺寸」页直接放大格子。") };
            r.Needs.Add(StorageExpansionHelper.IDENTIFIER);
            L.Add(r);
        }

        // ---------- 通用：哪些物品能作用于目标 ----------

        public class Usable { public string Id, Name, Effect; public GameItem Owned; public bool Have; }

        /// <summary>扫描你拥有的物品 + 全物品目录中的工具探针，找出能"点在"目标上的物品。</summary>
        static GameItem usableFor; static float usableTime; static List<Usable> usableCache;
        static bool usableIncludesCatalog;
        internal static void ClearCache()
        {
            ownedCounts = null;
            usableFor = null;
            usableCache = null;
        }

        public static List<Usable> UsableOn(GameItem target, bool includeCatalog = true)
        {
            if (target == usableFor && includeCatalog == usableIncludesCatalog && usableCache != null && Time.realtimeSinceStartup - usableTime < 1.5f) return usableCache;
            usableCache = ComputeUsable(target, includeCatalog);
            usableFor = target; usableIncludesCatalog = includeCatalog; usableTime = Time.realtimeSinceStartup;
            return usableCache;
        }

        static List<Usable> ComputeUsable(GameItem target, bool includeCatalog)
        {
            var res = new List<Usable>(); var seen = new HashSet<string>();
            if (target == null) return res;
            foreach (GameItem s in Game.OwnedItems())
            {
                if (s == null || s == target || seen.Contains(s.identifier)) continue;
                if (Targets(s, target)) { seen.Add(s.identifier); res.Add(new Usable { Id = s.identifier, Name = s.name, Owned = s, Have = true, Effect = ToolEffect(s.identifier) }); }
            }
            if (includeCatalog && ItemCatalog.Built)
                foreach (var kv in ItemCatalog.ToolProbes)
                {
                    if (seen.Contains(kv.Key)) continue;
                    if (Targets(kv.Value, target)) { seen.Add(kv.Key); res.Add(new Usable { Id = kv.Key, Name = ItemCatalog.NameOf(kv.Key), Have = false, Effect = ToolEffect(kv.Key) }); }
                }
            return res;
        }

        /// <summary>该物品能作用于你拥有的哪些物品。</summary>
        public static List<GameItem> TargetsOf(GameItem source)
        {
            var res = new List<GameItem>();
            if (source == null || source.canThisTargetItemFunc == null) return res;
            foreach (GameItem t in Game.OwnedItems()) if (t != source && Targets(source, t)) res.Add(t);
            return res;
        }

        public static bool Targets(GameItem s, GameItem t)
        {
            try
            {
                var can = s.canThisTargetItemFunc;
                if (can == null) return false;
                foreach (Func<GameItem, GameItem, bool> f in can.GetInvocationList())
                    if (f(s, t)) return true;
                return false;
            }
            catch { return false; }
        }

        /// <summary>写入原生提示框的精简版。</summary>
        public static void AppendToTooltip(RichTextBuilder b, GameItem it)
        {
            var reqs = Analyze(it);
            if (reqs.Count == 0) return;
            b.AddLine(Loc.T("◆ 需求提示"), true, RenderHandler.ColorPalette.Orange, bold: true);
            foreach (var r in reqs)
            {
                b.AddLine(Ui.StripTags(r.Title), true, r.Blocking ? RenderHandler.ColorPalette.LightRed : RenderHandler.ColorPalette.LightCyan);
                if (r.Needs.Count > 0) b.AddLine(Loc.T("  需要：") + Ui.StripTags(string.Join(" / ", r.Needs.Select(NeedText))), true, RenderHandler.ColorPalette.LightYellow);
            }
        }
    }
}
