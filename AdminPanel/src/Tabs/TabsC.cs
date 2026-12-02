using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace AdminPanel
{
    /// <summary>通用字段编辑器：对给定字段数组按类型画出可编辑行（带说明与锁定）。</summary>
    public static class FieldEditor
    {
        public static void Draw(object target, FieldInfo[] fields, string typeName, string filter = null, bool onlyDocumented = false)
        {
            if (target == null) { Ui.Note(Loc.T("（对象不存在）")); return; }
            foreach (FieldInfo f in fields)
            {
                if (f.IsStatic || f.IsLiteral) continue;
                if (f.Name.Contains("<")) continue;
                string key = typeName + "." + f.Name;
                Doc doc = Docs.Get(key);
                if (onlyDocumented && doc == null) continue;
                if (!string.IsNullOrEmpty(filter) && f.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 && (doc == null || doc.Title.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                Type t = f.FieldType; object v;
                try { v = f.GetValue(target); } catch { continue; }
                string label = doc != null ? doc.Title : f.Name;
                FieldInfo fi = f; object tg = target;
                if (t == typeof(int)) Ui.IntRow(label, (int)v, x => fi.SetValue(tg, x), doc, f.Name, 1, 10, key);
                else if (t == typeof(long)) Ui.LongRow(label, (long)v, x => fi.SetValue(tg, x), doc, f.Name, key);
                else if (t == typeof(float)) Ui.FloatRow(label, (float)v, x => fi.SetValue(tg, x), doc, f.Name, 0.1f, key);
                else if (t == typeof(double)) Ui.DoubleRow(label, (double)v, x => fi.SetValue(tg, x), doc, f.Name, 1, key);
                else if (t == typeof(bool)) Ui.BoolRow(label, (bool)v, x => fi.SetValue(tg, x), doc, f.Name, key);
                else if (t == typeof(string)) Ui.StringRow(label, (string)v, x => fi.SetValue(tg, x), doc, f.Name);
                else if (t.IsEnum) Ui.InfoRow(label, v + "  (" + t.Name + ")", doc?.Describe());
                else if (v is System.Collections.ICollection col) Ui.InfoRow(label, t.Name.Split('`')[0] + Loc.T("，") + col.Count + Loc.T(" 项"), doc?.Describe() ?? Loc.T("集合类型字段（只读显示数量）：") + f.Name);
            }
        }
    }

    // ============================ 经济店铺 ============================
    public static class TabEconomy
    {
        public static void Draw()
        {
            PlayerStore p = PlayerStore.Instance; StoreStation st = StoreStation.Instance;
            Ui.H1(Loc.T("经济与店铺"));
            Ui.BeginSection(Loc.T("资金"));
            Ui.IntRow(Loc.T("资金"), p.playerCash, v => p.playerCash = v, Docs.Get("PlayerStore.playerCash"), "playerCash", 100, 1000, "PlayerStore.playerCash");
            Ui.IntRow(Loc.T("人情点"), p.wildFavor, v => p.wildFavor = v, Docs.Get("PlayerStore.wildFavor"), "wildFavor", 10, 100, "PlayerStore.wildFavor");
            Ui.EndSection();
            Ui.BeginSection(Loc.T("房租 / 贷款 / 按揭"));
            Ui.IntRow(Loc.T("距交租天数"), p.dayUntilRent, v => p.dayUntilRent = v, Docs.Get("PlayerStore.dayUntilRent"), "dayUntilRent", 1, 7, "PlayerStore.dayUntilRent");
            Ui.IntRow(Loc.T("本期房租"), p.rentValue, v => p.rentValue = v, Docs.Get("PlayerStore.rentValue"), "rentValue", 10, 100, "PlayerStore.rentValue");
            Ui.IntRow(Loc.T("临时房租调整"), p.temporaryRent, v => p.temporaryRent = v, Docs.Get("PlayerStore.temporaryRent"), "temporaryRent", 10);
            Ui.IntRow(Loc.T("欠款"), p.loanValue, v => p.loanValue = v, Docs.Get("PlayerStore.loanValue"), "loanValue", 100, 1000);
            Ui.IntRow(Loc.T("距还贷天数"), p.dayUntilLoan, v => p.dayUntilLoan = v, Docs.Get("PlayerStore.dayUntilLoan"), "dayUntilLoan");
            Ui.BoolRow(Loc.T("店铺产权已付清"), p.IsPropertyPaid, v => p.IsPropertyPaid = v, Docs.Get("PlayerStore.IsPropertyPaid"));
            Ui.BoolRow(Loc.T("正在还按揭"), p.isPayingMortgage, v => p.isPayingMortgage = v, Docs.Get("PlayerStore.isPayingMortgage"));
            Ui.IntRow(Loc.T("按揭剩余周数"), p.mortgageWeekLeft, v => p.mortgageWeekLeft = v, Docs.Get("PlayerStore.mortgageWeekLeft"), "mortgageWeekLeft");
            Ui.IntRow(Loc.T("按揭每周还款"), p.mortgageWeeklyPayment, v => p.mortgageWeeklyPayment = v, Docs.Get("PlayerStore.mortgageWeeklyPayment"), "mortgageWeeklyPayment", 50);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("定价"));
            Ui.IntRow(Loc.T("零售加价 %"), p.retailMarkup, v => p.retailMarkup = v, Docs.Get("PlayerStore.retailMarkup"), "retailMarkup", 5, 0, "PlayerStore.retailMarkup");
            Ui.IntRow(Loc.T("违禁品加价·低 %"), p.contrabandMarkupLow, v => p.contrabandMarkupLow = v, Docs.Get("PlayerStore.contrabandMarkupLow"), "contrabandMarkupLow", 5);
            Ui.IntRow(Loc.T("违禁品加价·中 %"), p.contrabandMarkupMid, v => p.contrabandMarkupMid = v, Docs.Get("PlayerStore.contrabandMarkupMid"), "contrabandMarkupMid", 5);
            Ui.IntRow(Loc.T("违禁品加价·高 %"), p.contrabandMarkupHigh, v => p.contrabandMarkupHigh = v, Docs.Get("PlayerStore.contrabandMarkupHigh"), "contrabandMarkupHigh", 5);
            Ui.IntRow(Loc.T("违禁品加价·极高 %"), p.contrabandMarkupCritial, v => p.contrabandMarkupCritial = v, Docs.Get("PlayerStore.contrabandMarkupCritial"), "contrabandMarkupCritial", 5);
            Ui.IntRow(Loc.T("违禁品罚款比例 %"), p.contrabandFinePercentage, v => p.contrabandFinePercentage = v, Docs.Get("PlayerStore.contrabandFinePercentage"), "contrabandFinePercentage", 5);
            Ui.IntRow(Loc.T("法拍比例 %"), p.foreclosePercentage, v => p.foreclosePercentage = v, Docs.Get("PlayerStore.foreclosePercentage"), "foreclosePercentage", 5);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("客流与店况"));
            Ui.IntRow(Loc.T("店铺基础吸引力"), p.baseStoreAttractiveness, v => p.baseStoreAttractiveness = v, Docs.Get("PlayerStore.baseStoreAttractiveness"), "baseStoreAttractiveness", 10, 100, "PlayerStore.baseStoreAttractiveness");
            Ui.InfoRow(Loc.T("当前吸引力档位"), Safe.Get(() => StoreClientManager.GetAttractivenessTier()).ToString(), Loc.T("0 = 普通；1 = 吸引力≥400（富裕顾客权重提高）；2 = ≥650。顾客数量阈值：200/250/500 各多 1 名普通顾客。"));
            Ui.IntRow(Loc.T("投影仪吸引力加成"), p.projectorAttractivenessBonus, v => p.projectorAttractivenessBonus = v, Docs.Get("PlayerStore.projectorAttractivenessBonus"), "projectorAttractivenessBonus", 10);
            Ui.IntRow(Loc.T("交易机讲价加成"), p.dealMakerBargainBonus, v => p.dealMakerBargainBonus = v, Docs.Get("PlayerStore.dealMakerBargainBonus"), "dealMakerBargainBonus", 5, 0, "PlayerStore.dealMakerBargainBonus");
            Ui.IntRow(Loc.T("垃圾等级"), p.garbageLevel, v => p.garbageLevel = v, Docs.Get("PlayerStore.garbageLevel"), "garbageLevel", 1, 0, "PlayerStore.garbageLevel");
            Ui.BoolRow(Loc.T("通电"), p.isPowerOn, v => p.isPowerOn = v, Docs.Get("PlayerStore.isPowerOn"), null, "PlayerStore.isPowerOn");
            Ui.IntRow(Loc.T("今晚剩余外出次数"), p.visitLeftTonight, v => p.visitLeftTonight = v, Docs.Get("PlayerStore.visitLeftTonight"), "visitLeftTonight");
            Ui.EndSection();
            Ui.BeginSection(Loc.T("空间站"));
            Ui.IntRow(Loc.T("游戏天数"), st.dayCounter, v => st.dayCounter = v, Docs.Get("StoreStation.dayCounter"), "dayCounter");
            Ui.IntRow(Loc.T("秩序"), st.order, v => st.order = v, Docs.Get("StoreStation.order"), "order");
            Ui.IntRow(Loc.T("人流"), st.traffic, v => st.traffic = v, Docs.Get("StoreStation.traffic"), "traffic");
            Ui.IntRow(Loc.T("幸福度"), st.happiness, v => st.happiness = v, Docs.Get("StoreStation.happiness"), "happiness");
            Ui.IntRow(Loc.T("今日沟水纯度"), st.todayGutterflowPurity, v => st.todayGutterflowPurity = v, Docs.Get("StoreStation.todayGutterflowPurity"), "todayGutterflowPurity", 10, 100);
            Ui.IntRow(Loc.T("今日锈水纯度"), st.todayRustwaterPurity, v => st.todayRustwaterPurity = v, Docs.Get("StoreStation.todayRustwaterPurity"), "todayRustwaterPurity", 10, 100);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("解锁状态"), Loc.T("这些开关对应游戏里的'设施/功能解锁'。直接打开相当于跳过对应的剧情/购买步骤。"));
            Ui.BoolRow(Loc.T("自动售货机"), p.isVendingMachineUnlocked, v => { if (v) Safe.Run(Loc.T("售货机"), () => VendingMachineHelper.UnlockVendingMachine()); else p.isVendingMachineUnlocked = false; }, Docs.Get("PlayerStore.isVendingMachineUnlocked"));
            Ui.BoolRow(Loc.T("售水机"), p.isVendingFountainUnlocked, v => { if (v) Safe.Run(Loc.T("售水机"), VendingFountainHelper.UnlockVendingFountain); else p.isVendingFountainUnlocked = false; }, Docs.Get("PlayerStore.isVendingFountainUnlocked"));
            Ui.BoolRow(Loc.T("霰弹枪（可开枪）"), p.isShootingUnlocked, v => { if (v) Safe.Run(Loc.T("霰弹枪"), Shotgun.Unlock); else p.isShootingUnlocked = false; }, Docs.Get("PlayerStore.isShootingUnlocked"));
            Ui.BoolRow(Loc.T("营业许可证"), p.hasBusinessPermit, v => p.hasBusinessPermit = v, Docs.Get("PlayerStore.hasBusinessPermit"));
            Ui.BoolRow(Loc.T("报纸"), p.isNewspaperUnlocked, v => p.isNewspaperUnlocked = v, new Doc { Title = Loc.T("报纸已解锁"), Desc = Loc.T("每天早上收到报纸（新闻/事件预告）。") });
            Ui.BoolRow(Loc.T("地下网络"), p.isNetworkIntroduced, v => p.isNetworkIntroduced = v, new Doc { Title = Loc.T("地下网络已开启"), Desc = Loc.T("能否使用地下网络（Wild Network）购买升级。") });
            Ui.BoolRow(Loc.T("夜间外出"), p.isAfterhoursIntroduced, v => p.isAfterhoursIntroduced = v, new Doc { Title = Loc.T("夜间外出已开启"), Desc = Loc.T("能否在打烊后去其它地点（Afterhours）。") });
            Ui.BoolRow(Loc.T("鉴定公会"), p.isAppraisalIntroduced, v => p.isAppraisalIntroduced = v, new Doc { Title = Loc.T("鉴定公会已开启"), Desc = Loc.T("能否接鉴定委托。") });
            Ui.IntRow(Loc.T("鉴定师等级"), p.appraiserLevel, v => p.appraiserLevel = v, Docs.Get("PlayerStore.appraiserLevel"), "appraiserLevel", 1, 0, null, 0, 10);
            Ui.DoubleRow(Loc.T("鉴定进度"), p.appraisalProgress, v => p.appraisalProgress = v, Docs.Get("PlayerStore.appraisalProgress"), "appraisalProgress", 10);
            Ui.EndSection();
        }
    }

    // ============================ 安保 ============================
    public static class TabSecurity
    {
        public static void Draw()
        {
            PlayerStore p = PlayerStore.Instance; SecData s = p.secData; StoreClientManager m = p.storeClientManager;
            Ui.H1(Loc.T("安保与罪行"));
            Ui.BeginSection(Loc.T("案件概况"));
            Ui.InfoRow(Loc.T("怀疑罪名"), Ui.StripTags(Safe.Get(() => s.GetSuspectedCrimeDisplay(), "-")));
            Ui.InfoRow(Loc.T("罪行总值 / 罚款"), Safe.Get(() => s.GetTotalCrimeValue()) + " / " + Safe.Get(() => s.GetFineValue()), Loc.T("罪行总值决定派来的警官级别和判决；罚款为被定罪时需缴纳的金额。"));
            Ui.InfoRow(Loc.T("预计判决"), Ui.StripTags(Safe.Get(() => s.GetProjectedSentence(), "-")));
            Ui.InfoRow(Loc.T("安保行动"), Ui.StripTags(Safe.Get(() => s.GetAction(), "-")) + Loc.T("   负责警官：") + s.assignedCaseOfficer);
            Ui.SliderRow(Loc.T("证据等级"), s.evidenceLevel, 0, 100, v => s.evidenceLevel = (int)v, Docs.Get("SecData.evidenceLevel"), "evidenceLevel", true, "SecData.evidenceLevel");
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("清空全部罪行"), Loc.T("调用 SecData.ResetCrime()：罪行记录、证据全部清零。"), Ui.ButtonPrimary)) Safe.Run(Loc.T("清罪"), () => { s.ResetCrime(); s.evidenceLevel = 0; });
            if (Ui.Btn(Loc.T("模拟犯罪（测试）"), Loc.T("开发者函数：记一笔贿赂+门禁卡走私，证据 98%（用于测试警官流程）。"), Ui.ButtonDanger)) Safe.Run(Loc.T("犯罪"), DebugPanel.CommitCrime);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Ui.EndSection();

            Ui.BeginSection(Loc.T("罪行明细"), Loc.T("每类罪行的'当前值/累计值'。当前值用于本次案件，累计值用于历史统计。"));
            for (int i = 0; i < s.crimeTypes.Count; i++)
            {
                int idx = i;
                Ui.IntRow(CrimeName(s.crimeTypes[i]), s.crimeAmount[i], v => s.crimeAmount[idx] = Math.Max(0, v), new Doc { Title = CrimeName(s.crimeTypes[i]), Desc = Loc.T("罪行代码 ") + s.crimeTypes[i] + Loc.T("，累计 ") + (i < s.crimeAmountTotal.Count ? s.crimeAmountTotal[i] : 0) }, s.crimeTypes[i], 50, 500);
            }
            Ui.EndSection();

            Ui.BeginSection(Loc.T("检查与举报"));
            Ui.IntRow(Loc.T("距下次检查天数"), m.dayUntilInspection, v => m.dayUntilInspection = v, Docs.Get("StoreClientManager.dayUntilInspection"), "dayUntilInspection", 1, 0, "StoreClientManager.dayUntilInspection");
            Ui.IntRow(Loc.T("距上次检查天数"), m.daySinceInspection, v => m.daySinceInspection = v, Docs.Get("StoreClientManager.daySinceInspection"), "daySinceInspection");
            Ui.IntRow(Loc.T("距上次通缉犯天数"), m.daySinceWantedWasQueued, v => m.daySinceWantedWasQueued = v, Docs.Get("StoreClientManager.daySinceWantedWasQueued"), "daySinceWantedWasQueued");
            Ui.IntRow(Loc.T("错误举报次数"), p.wrongfulReportCount, v => p.wrongfulReportCount = v, Docs.Get("PlayerStore.wrongfulReportCount"), "wrongfulReportCount", 1, 0, "PlayerStore.wrongfulReportCount");
            Ui.BoolRow(Loc.T("安保警报激活"), p.isSecurityAlarmActive, v => p.isSecurityAlarmActive = v, Docs.Get("PlayerStore.isSecurityAlarmActive"));
            Ui.EndSection();

            Ui.BeginSection(Loc.T("隐性累计（达到阈值会转为罪行）"));
            FieldEditor.Draw(s, typeof(SecData).GetFields(), "SecData", null, true);
            Ui.EndSection();
        }

        static string CrimeName(string c)
        {
            switch (c)
            {
                case "WEAPON_TRAFFICKING": return Loc.T("武器走私"); case "DRUG_TRAFFICKING": return Loc.T("毒品走私"); case "CARD_TRAFFICKING": return Loc.T("门禁卡走私");
                case "CONTRABAND_TRAFFICKING": return Loc.T("违禁品走私"); case "BRIBERY": return Loc.T("行贿"); case "FRAUD": return Loc.T("欺诈"); case "ENDANGERMENT": return Loc.T("危害公共安全");
                case "FENCING": return Loc.T("销赃"); case "OPERATING_WITHOUT_LICENSE": return Loc.T("无证经营"); case "MANSLAUGHTER": return Loc.T("过失杀人");
            }
            return c;
        }
    }

    // ============================ 健康 ============================
    public static class TabHealth
    {
        public static void Draw()
        {
            HealthData h = PlayerStore.Instance.healthData;
            Ui.H1(Loc.T("健康"));
            Ui.BeginSection(Loc.T("伤势与运气"));
            Ui.IntRow(Loc.T("伤势等级"), h.woundState, v => h.woundState = Math.Max(0, v), Docs.Get("HealthData.woundState"), "woundState", 1, 0, "HealthData.woundState");
            Ui.BoolRow(Loc.T("伤势稳定"), h.isWoundStable, v => h.isWoundStable = v, Docs.Get("HealthData.isWoundStable"));
            Ui.IntRow(Loc.T("幸运值"), h.luck, v => h.luck = v, Docs.Get("HealthData.luck"), "luck", 10, 100, "HealthData.luck");
            Ui.IntRow(Loc.T("液体幸运剩余天数"), h.liquidLuckDaysLeft, v => h.liquidLuckDaysLeft = v, Docs.Get("HealthData.liquidLuckDaysLeft"), "liquidLuckDaysLeft");
            Ui.EndSection();
            Ui.BeginSection(Loc.T("成瘾"), Loc.T("成瘾是开局特性的一种。超过 3 天不摄入出现戒断减益（交易价格惩罚），20 天后自愈。"));
            var add = Safe.Get(() => h.GetAddictions(), new List<string>());
            Ui.InfoRow(Loc.T("当前成瘾"), add.Count == 0 ? Loc.T("无") : string.Join(Loc.T("、"), add), null, add.Count > 0 ? Ui.ValueWarn : null);
            Ui.InfoRow(Loc.T("成瘾总惩罚"), Safe.Get(() => h.GetTotalAddictionPenalty()) + "%");
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("移除全部成瘾"), Loc.T("从开局特性中删除所有成瘾特性，并重置天数。"), Ui.ButtonPrimary))
                Safe.Run(Loc.T("戒瘾"), () => { foreach (string a in add) PlayerStore.Instance.startingPerks.RemoveAll(x => x.id == a); h.daysSinceAlcoholConsumption = h.daysSinceNicotineConsumption = h.daysSinceNarcoticConsumption = 0; Safe.Run(Loc.T("刷新"), h.RefreshAddictionPenaltyFeatures); });
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Ui.EndSection();
            Ui.BeginSection(Loc.T("全部健康字段"));
            FieldEditor.Draw(h, typeof(HealthData).GetFields(), "HealthData");
            Ui.EndSection();
        }
    }

    // ============================ 难度规则 ============================
    public static class TabDifficulty
    {
        static int compare = 1;
        public static void Draw()
        {
            Ui.H1(Loc.T("难度规则"));
            Difficulty cur = Safe.Get(() => Difficulty.Current);
            DifficultyRules r = cur?.rules;
            if (r == null) { Ui.Note(Loc.T("无法读取难度。")); return; }
            Ui.Para(Loc.T("当前：") + Ui.B(Safe.Get(() => cur.GetTitle(), cur.id)) + Loc.T("（") + cur.id + Loc.T("）。修改立即生效于本次游戏进程；勾选「自动应用」并点「保存为自定义覆盖」后，以后每次开新局/读档都会自动套用。右侧对比列显示某个原版难度的值。"));
            GUILayout.BeginHorizontal();
            Cheats.ApplyDifficultyOverrides.Set(Ui.Toggle(Cheats.ApplyDifficultyOverrides, Cheats.ApplyDifficultyOverrides.Label, Cheats.ApplyDifficultyOverrides.Hint));
            if (Ui.Btn(Loc.T("保存为自定义覆盖"), Loc.T("把当前所有规则值保存（与'普通'难度不同的部分），开局/读档时自动写回。"), Ui.ButtonPrimary))
            {
                DifficultyOverrides.Values.Clear();
                DifficultyRules n = Difficulty.Normal.rules;
                foreach (var f in typeof(DifficultyRules).GetFields())
                {
                    object a = f.GetValue(r), b = f.GetValue(n);
                    if (!Equals(a, b)) DifficultyOverrides.Values[f.Name] = Convert.ToString(a, CultureInfo.InvariantCulture);
                }
                DifficultyOverrides.Save(); Log.Add(Loc.T("保存难度覆盖 ") + DifficultyOverrides.Values.Count + Loc.T(" 项"));
            }
            if (Ui.Btn(Loc.T("清除覆盖"), Loc.T("删除保存的自定义覆盖。"), Ui.ButtonSmall)) { DifficultyOverrides.Values.Clear(); DifficultyOverrides.Save(); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("一键套用原版："), Ui.Label, GUILayout.Width(110));
            var all = Safe.Get(() => Difficulty.GetAll(), new List<Difficulty>());
            foreach (var d in all)
                if (Ui.Btn(Safe.Get(() => d.GetTitle(), d.id), Loc.T("把 ") + d.id + Loc.T(" 难度的全部规则复制到当前难度。"), Ui.ButtonSmall))
                    foreach (var f in typeof(DifficultyRules).GetFields()) f.SetValue(r, f.GetValue(d.rules));
            GUILayout.FlexibleSpace();
            GUILayout.Label(Loc.T("对比："), Ui.Label, GUILayout.Width(50));
            compare = Ui.Choice(Mathf.Clamp(compare, 0, Math.Max(0, all.Count - 1)), all.Select(d => d.id).ToArray(), all.Count, Ui.ButtonSmall);
            GUILayout.EndHorizontal();
            DifficultyRules cmp = all.Count > compare ? all[compare].rules : null;
            Ui.Sep();
            foreach (var f in typeof(DifficultyRules).GetFields())
            {
                Doc doc = Docs.Get("DifficultyRules." + f.Name);
                FieldInfo fi = f;
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                object v = f.GetValue(r);
                if (f.FieldType == typeof(int)) Ui.IntRow(f.Name, (int)v, x => fi.SetValue(r, x), doc, f.Name, 1, 10);
                else if (f.FieldType == typeof(float)) Ui.FloatRow(f.Name, (float)v, x => fi.SetValue(r, x), doc, f.Name, 0.05f);
                else if (f.FieldType == typeof(bool)) Ui.BoolRow(f.Name, (bool)v, x => fi.SetValue(r, x), doc, f.Name);
                GUILayout.EndVertical();
                if (cmp != null)
                {
                    object c = f.GetValue(cmp);
                    GUILayout.Label((Equals(c, v) ? "" : "≠ ") + Convert.ToString(c, CultureInfo.InvariantCulture), Equals(c, v) ? Ui.LabelDim : Ui.ValueWarn, GUILayout.Width(80));
                }
                GUILayout.EndHorizontal();
            }
        }
    }

    // ============================ 升级与特性 ============================
    public static class TabUpgrades
    {
        static string filter = ""; static int sub;
        public static void Draw()
        {
            Ui.H1(Loc.T("升级与特性"));
            sub = Ui.Tabs(sub, new[] { Loc.T("地下网络升级"), Loc.T("开局特性（局内）") });
            Ui.Sep();
            if (sub == 0) Network(); else Perks();
        }

        static void Network()
        {
            PlayerStore p = PlayerStore.Instance;
            Ui.Para(Loc.T("网络升级相当于游戏里的'建筑/设施/服务解锁'（水龙头、水产、许可证、房东宽限、退休枪匠……）。「解锁」会执行游戏原本的解锁效果；「锁回」只把状态改回未购买，已产生的效果（例如已发放的物品）不会撤销。"));
            filter = Widgets.Search("up_filter", filter, Loc.T("按名称或 ID 搜索"));
            GUILayout.BeginHorizontal();
            if (Ui.Btn(Loc.T("解锁全部（不含已解锁）"), Loc.T("逐个调用 Unlock()。部分升级之间互斥/有前置，全解锁可能带来非常规组合。"), Ui.ButtonDanger))
                foreach (var u in p.networkUpgrade.Values.ToList()) if (!u.IsUnlocked()) Safe.Run(Loc.T("解锁 ") + u.id, u.Unlock);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            foreach (var u in p.networkUpgrade.Values.OrderBy(x => x.id))
            {
                string title = Ui.StripTags(Safe.Get(() => u.GetLocalizedTitle(), u.id));
                if (!string.IsNullOrEmpty(filter) && (title + u.id).IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                GUILayout.BeginHorizontal(Ui.Panel);
                string st = u.IsUnlocked() ? Ui.Col(Loc.T("● 已解锁"), Ui.Good) : u.state == 1 ? Ui.Col(Loc.T("◐ 冷却/已用"), Ui.Warn) : Ui.Col(Loc.T("○ 未解锁"), Ui.Dim);
                GUILayout.Label(st, Ui.Value, GUILayout.Width(90));
                GUILayout.Label(Ui.B(title), Ui.Value, GUILayout.Width(280));
                GUILayout.Label(u.id, Ui.LabelDim, GUILayout.Width(220));
                GUILayout.Label(Loc.T("价格 ") + Safe.Get(() => u.GetCost()), Ui.LabelDim, GUILayout.Width(90));
                Ui.Hint(title, Ui.StripTags(Safe.Get(() => u.GetLocalizedDescription(), "")) + (u.prerequisite != null && u.prerequisite.Count > 0 ? Loc.T("\n前置：") + string.Join(Loc.T("、"), u.prerequisite) : "") + (u.isRepeatable ? Loc.T("\n可重复购买") : "") + (u.cooldownDuration > 0 ? Loc.T("\n冷却 ") + u.cooldownDuration + Loc.T(" 天（当前 ") + u.cooldownCurrent + Loc.T("）") : ""));
                var uu = u;
                if (!u.IsUnlocked()) { if (GUILayout.Button(Loc.T("解锁"), Ui.ButtonSmall, GUILayout.Width(48))) Safe.Run(Loc.T("解锁 ") + u.id, () => { uu.Unlock(); Log.Add(Loc.T("解锁升级 ") + uu.id); }); }
                else if (GUILayout.Button(Loc.T("锁回"), Ui.ButtonSmall, GUILayout.Width(48))) { uu.state = 0; Log.Add(Loc.T("锁回升级 ") + uu.id); }
                if (u.cooldownCurrent > 0 && GUILayout.Button(Loc.T("清冷却"), Ui.ButtonSmall, GUILayout.Width(56))) { uu.cooldownCurrent = 0; if (uu.state == 1) uu.state = 0; }
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
        }

        static void Perks()
        {
            PlayerStore p = PlayerStore.Instance;
            Ui.Para(Loc.T("开局特性（Starting Perks）在局内依然随时被检查（例如'外交官''成瘾''债务'）。这里可以在局内直接添加/移除。部分特性只在开局时执行一次性效果（如初始资金），中途添加不会补发。"));
            var active = p.startingPerks ?? new List<StartingPerk>();
            var defs = Safe.Get(() => StartingPerkList.AllPerkDefinitionsWithMods(), new List<StartingPerk>());
            foreach (var d in defs)
            {
                bool on = active.Any(x => x.id == d.id);
                GUILayout.BeginHorizontal(Ui.Panel);
                string name = Ui.StripTags(Safe.Get(() => d.GetLocalizedDisplayName(), d.id));
                GUILayout.Label((on ? Ui.Col("● ", Ui.Good) : Ui.Col("○ ", Ui.Dim)) + Ui.B(name), Ui.Value, GUILayout.Width(260));
                GUILayout.Label(Loc.T("点数 ") + d.cost + (d.maxSlot != 0 ? Loc.T(" 槽+") + d.maxSlot : ""), Ui.LabelDim, GUILayout.Width(100));
                GUILayout.Label(Ui.StripTags(Safe.Get(() => d.GetLocalizedDescription(), "")), Ui.LabelSmall);
                Ui.Hint(name, Ui.StripTags(Safe.Get(() => d.GetLocalizedDescription(), "")) + Loc.T("\nID：") + d.id + Loc.T("   类型：") + d.type + (d.incompatiblePerks != null && d.incompatiblePerks.Count > 0 ? Loc.T("\n互斥：") + string.Join(Loc.T("、"), d.incompatiblePerks) : ""));
                var dd = d;
                if (!on) { if (GUILayout.Button(Loc.T("添加"), Ui.ButtonSmall, GUILayout.Width(48))) { active.Add(dd); Log.Add(Loc.T("添加特性 ") + dd.id); } }
                else if (GUILayout.Button(Loc.T("移除"), Ui.ButtonSmall, GUILayout.Width(48))) { active.RemoveAll(x => x.id == dd.id); Log.Add(Loc.T("移除特性 ") + dd.id); }
                GUILayout.EndHorizontal();
            }
        }
    }

    // ============================ 局外 / 开局 ============================
    public static class TabMeta
    {
        public static void Draw()
        {
            Ui.H1(Loc.T("局外与开局设置"));
            Ui.Para(Loc.T("这些设置保存在本机，对之后的新游戏生效（主菜单即可修改）。"));
            Ui.BeginSection(Loc.T("开局特性选择界面"), Loc.T("原版：3 点特性点、基础 4 个特性槽；第一局无法自选特性；互斥特性不能同时选。"));
            Ui.IntRow(Loc.T("额外特性点"), Cheats.BonusPerkPoints, v => { Cheats.BonusPerkPoints = Math.Max(0, v); Cheats.SaveNumbers(); }, new Doc { Title = Loc.T("额外特性点"), Desc = Loc.T("在原版 3 点基础上增加的可用点数（开局界面与局内'思维重编程器'都生效）。"), Effect = Loc.T("越多能选越强/越多的正面特性。"), Vanilla = Loc.T("0（即总共 3 点）") }, "bonus_points", 1, 5, null, 0, 99);
            Ui.IntRow(Loc.T("额外特性槽"), Cheats.BonusPerkSlots, v => { Cheats.BonusPerkSlots = Math.Max(0, v); Cheats.SaveNumbers(); }, new Doc { Title = Loc.T("额外特性槽"), Desc = Loc.T("在原版 4 个槽位基础上增加可选特性数量上限。"), Vanilla = Loc.T("0（即 4 个）") }, "bonus_slots", 1, 5, null, 0, 99);
            GUILayout.BeginHorizontal();
            Cheats.IgnorePerkConflicts.Set(Ui.Toggle(Cheats.IgnorePerkConflicts, Cheats.IgnorePerkConflicts.Label, Cheats.IgnorePerkConflicts.Hint));
            Cheats.UnlockFirstRunPerks.Set(Ui.Toggle(Cheats.UnlockFirstRunPerks, Cheats.UnlockFirstRunPerks.Label, Cheats.UnlockFirstRunPerks.Hint));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            int runs = Safe.Get(() => SaveFiles.IndexLoad("totalRunCount", 0));
            Ui.IntRow(Loc.T("总局数（全局记录）"), runs, v => Safe.Run(Loc.T("改总局数"), () => SaveFiles.IndexSave("totalRunCount", Math.Max(0, v))), new Doc { Title = Loc.T("总局数"), Desc = Loc.T("存档索引里记录的已开始局数。为 0 时游戏视为'首局'（锁定特性选择、展示新手引导）。"), Risk = Loc.T("只影响首局判定等元进度") }, "totalRunCount");
            Ui.EndSection();

            Ui.BeginSection(Loc.T("开局赠送"), Loc.T("开始新游戏时自动发放（OnNewGameStarted 时执行）。"));
            Ui.IntRow(Loc.T("开局额外资金"), Cheats.StartBonusCash, v => { Cheats.StartBonusCash = v; Cheats.SaveNumbers(); }, new Doc { Title = Loc.T("开局额外资金"), Desc = Loc.T("新游戏开始时额外加的信用点（可为负，增加难度）。"), Vanilla = "0" }, "start_cash", 100, 1000);
            Ui.IntRow(Loc.T("开局额外人情点"), Cheats.StartBonusFavor, v => { Cheats.StartBonusFavor = v; Cheats.SaveNumbers(); }, new Doc { Title = Loc.T("开局额外人情点"), Desc = Loc.T("新游戏开始时额外加的地下网络人情点。"), Vanilla = "0" }, "start_favor", 50, 500);
            Ui.StringRow(Loc.T("开局额外物品"), Cheats.StartBonusItems, v => { Cheats.StartBonusItems = v; Cheats.SaveNumbers(); }, new Doc { Title = Loc.T("开局额外物品"), Desc = Loc.T("物品 ID 列表，逗号分隔，可写数量：例如  magnifier, labeler, metal_ingot*5 。ID 可在「物资」页查看。") });
            Ui.EndSection();

            Ui.BeginSection(Loc.T("新游戏参数（主菜单 → 新游戏 流程中使用）"));
            NewGameData ng = NewGameData.Instance;
            if (ng == null) Ui.Note(Loc.T("NewGameData 尚未创建（进入新游戏流程后可修改）。"));
            else
            {
                Ui.BoolRow(Loc.T("跳过开场"), ng.skipIntro, v => ng.skipIntro = v, new Doc { Title = Loc.T("跳过开场"), Desc = Loc.T("跳过开场剧情（前 13 天的引导客人提前结束）。") });
                Ui.BoolRow(Loc.T("无尽模式"), ng.endlessMode, v => ng.endlessMode = v, new Doc { Title = Loc.T("无尽模式"), Desc = Loc.T("不因剧情目标结束游戏。") });
                Ui.BoolRow(Loc.T("关闭教程提示"), ng.disableTutorialHint, v => ng.disableTutorialHint = v, new Doc { Title = Loc.T("关闭教程提示") });
                Ui.StringRow(Loc.T("难度 ID"), ng.difficultyId, v => ng.difficultyId = v, new Doc { Title = Loc.T("难度 ID"), Desc = Loc.T("cozy / normal / hard / challenge 或 Mod 难度 ID。") });
                Ui.InfoRow(Loc.T("开局类型 / 剧本"), ng.startType + " / " + ng.startScenarioId);
            }
            Ui.EndSection();
        }
    }

    // ============================ 容器尺寸 ============================
    public static class TabContainers
    {
        static string filter = "";
        public static void Draw()
        {
            Ui.H1(Loc.T("容器尺寸"));
            Ui.Para(Loc.T("修改背包/储物舱/箱子的格子数（宽×高）。设置按物品 ID 保存，每 2 秒自动套用到你拥有的同类容器，读档后依旧生效。建议只'放大'：缩小时超出范围的物品可能显示异常。"));
            GUILayout.BeginHorizontal();
            ScrollGrid.Enabled.Set(Ui.Toggle(ScrollGrid.Enabled, ScrollGrid.Enabled.Label, ScrollGrid.Enabled.Hint));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Ui.Note(ScrollGrid.Enabled
                ? Loc.T("滚动显示已开启：放大的容器窗口保持原版大小。鼠标放在格子上用滚轮上下滚动，Shift+滚轮左右滚动，也可以拖动右侧/底部的滚动条。拖着物品时也能滚动，方便放到下面的格子。")
                : Loc.T("滚动显示已关闭：窗口会随格子一起变大，可能遮住其它窗口。"));
            Ui.Note(Loc.T("删除某个容器的覆盖后，如果里面的物品都放得下，会自动缩回原版尺寸；放不下时保持放大，先把物品挪走即可。"));
            if (Game.InRun)
            {
                Ui.BeginSection(Loc.T("店铺里的固定容器"), Loc.T("主背包、展示柜、柜台、档案夹、垃圾桶等不属于任何物品的格子。原始尺寸在第一次修改时记下。"));
                foreach (var st in Cheats.StationGrids)
                {
                    GameGridInventory g = Safe.Get(st.Get);
                    if (g?.inventoryShape == null) continue;
                    Vector2Int cur = new Vector2Int(g.inventoryShape.width, g.inventoryShape.height);
                    Vector2Int orig = Cheats.KnownStationOriginal(st.Key) ?? cur;
                    SizeRow(st.Key, null, Ui.B(st.Name), st.Hint, orig, cur, Cheats.IsRect(g));
                }
                Ui.EndSection();

                Ui.BeginSection(Loc.T("我拥有的容器"), Loc.T("背包、箱子、储物舱等，按种类合并：同一种容器一起改。"));
                var groups = Game.OwnedItems().Where(i => i?.contentWindow?.childElement is GameGridInventory gg && gg.inventoryShape != null)
                    .GroupBy(i => i.identifier).OrderBy(gr => gr.First().name).ToList();
                if (groups.Count == 0) Ui.Note(Loc.T("你目前没有带格子的容器。"));
                foreach (var gr in groups)
                {
                    GameItem first = gr.First();
                    var g = (GameGridInventory)first.contentWindow.childElement;
                    Vector2Int cur = new Vector2Int(g.inventoryShape.width, g.inventoryShape.height);
                    Vector2Int van = Cheats.VanillaSize(gr.Key);
                    SizeRow(gr.Key, Widgets.ItemSprite(first), Ui.B(first.name) + (gr.Count() > 1 ? " ×" + gr.Count() : ""), null, van.x > 0 ? van : cur, cur, Cheats.IsRect(g));
                }
                Ui.EndSection();
            }

            Ui.BeginSection(Loc.T("已设置的覆盖（") + Cheats.ContainerOverrides.Count + Loc.T("）"));
            if (Cheats.ContainerOverrides.Count == 0) Ui.Note(Loc.T("无"));
            foreach (var kv in Cheats.ContainerOverrides.ToList())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(KeyName(kv.Key), Ui.Value, GUILayout.Width(320));
                GUILayout.Label(kv.Value.x + " × " + kv.Value.y, Ui.Value, GUILayout.Width(80));
                if (GUILayout.Button(Loc.T("还原"), Ui.ButtonSmall, GUILayout.Width(48))) Commit(kv.Key, null);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            Ui.EndSection();

            Ui.BeginSection(Loc.T("全部容器类物品（含还没拥有的）"));
            if (!ItemCatalog.Built) { if (!ItemCatalog.Building && Ui.Btn(Loc.T("建立物品目录（读取容器原始尺寸）"), null, Ui.ButtonPrimary)) AdminHost.StartRoutine(ItemCatalog.Build()); else Ui.Note(Loc.T("建立中 ") + ItemCatalog.Progress + "/" + ItemCatalog.Total); Ui.EndSection(); return; }
            filter = Widgets.Search("cont_filter", filter, Loc.T("搜索容器"));
            foreach (var i in ItemCatalog.All.Where(x => x.ContainerW > 0 && (string.IsNullOrEmpty(filter) || x.SearchKey.Contains(filter.ToLowerInvariant()))).Take(150))
            {
                var orig = new Vector2Int(i.ContainerW, i.ContainerH);
                SizeRow(i.Id, i.Sprite, i.Name, null, orig, Cheats.ContainerOverrides.TryGetValue(i.Id, out Vector2Int ov) ? ov : orig, true);
            }
            if (Game.InRun && Ui.Btn(Loc.T("立即应用"), Loc.T("不用等 2 秒，马上把所有覆盖套用到当前的容器。"), Ui.ButtonPrimary)) Cheats.ApplyContainerOverrides();
            Ui.EndSection();
        }

        static string KeyName(string key)
        {
            var st = Cheats.StationGrids.FirstOrDefault(s => s.Key == key);
            return st != null ? st.Name : ItemCatalog.NameOf(key) + Ui.Col("  " + key, Ui.Dim);
        }

        // 正在编辑、还没点「应用」的尺寸（逐字输入不再立刻生效：输 20 时不会先把箱子缩成 2）
        static readonly Dictionary<string, Vector2Int> pendingSize = new Dictionary<string, Vector2Int>();
        static readonly Dictionary<string, string> rowMessage = new Dictionary<string, string>();

        /// <summary>一行尺寸编辑：原版 / 当前 / 宽高输入 / 应用 / ×2 / 还原；有问题时下面一行说明并给出「强制还原」。</summary>
        static void SizeRow(string key, Sprite sprite, string label, string hint, Vector2Int orig, Vector2Int cur, bool rect)
        {
            bool has = Cheats.ContainerOverrides.TryGetValue(key, out Vector2Int target);
            if (!has) target = cur;
            Vector2Int edit = pendingSize.TryGetValue(key, out Vector2Int p) ? p : target;

            GUILayout.BeginHorizontal();
            if (sprite != null) Ui.DrawSprite(sprite, 26, 26); else GUILayout.Space(30);
            GUILayout.Label(label, Ui.Value, GUILayout.Width(220));
            if (hint != null) Ui.Hint(Ui.StripTags(label), hint);
            string state = cur == orig ? Ui.Col(Loc.T("原版 ") + orig.x + "×" + orig.y, Ui.Dim)
                                       : Ui.Col(Loc.T("现 ") + cur.x + "×" + cur.y, Ui.Accent) + Ui.Col(Loc.T("（原版 ") + orig.x + "×" + orig.y + Loc.T("）"), Ui.Dim);
            GUILayout.Label(state, Ui.Value, GUILayout.Width(170));
            if (!rect)
            {
                GUILayout.Label(Ui.Col(Loc.T("异形格子，不支持改尺寸"), Ui.Dim), Ui.LabelSmall);
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
                return;
            }
            GUILayout.Label(Loc.T("宽"), Ui.LabelDim, GUILayout.Width(18));
            Ui.NumberInput("cw_" + key, edit.x.ToString(), s => { if (int.TryParse(s, out int w) && w > 0 && w <= 60) { pendingSize[key] = new Vector2Int(w, edit.y); rowMessage.Remove(key); return true; } return false; }, 46);
            GUILayout.Label(Loc.T("高"), Ui.LabelDim, GUILayout.Width(18));
            Ui.NumberInput("ch_" + key, edit.y.ToString(), s => { if (int.TryParse(s, out int h) && h > 0 && h <= 40) { pendingSize[key] = new Vector2Int(edit.x, h); rowMessage.Remove(key); return true; } return false; }, 46);

            bool dirty = pendingSize.ContainsKey(key) && edit != target;
            GUI.enabled = dirty && Game.InRun;
            if (GUILayout.Button(Loc.T("应用"), dirty ? Ui.ButtonPrimary : Ui.ButtonSmall, GUILayout.Width(44))) Commit(key, edit == orig ? (Vector2Int?)null : edit);
            GUI.enabled = true;
            Ui.Hint(Loc.T("应用"), Loc.T("把输入的宽高套用到容器上。缩小时如果里面的物品放不下，会保持原样并提示。"));
            if (GUILayout.Button("×2", Ui.ButtonSmall, GUILayout.Width(34))) Commit(key, new Vector2Int(Math.Min(60, orig.x * 2), Math.Min(40, orig.y * 2)));
            Ui.Hint(Loc.T("加倍"), Loc.T("宽高都变成原版的 2 倍（最大 60×40），立即生效。"));
            GUI.enabled = has || cur != orig || pendingSize.ContainsKey(key);
            if (GUILayout.Button(Loc.T("还原"), Ui.ButtonSmall, GUILayout.Width(44))) Commit(key, null);
            GUI.enabled = true;
            Ui.Hint(Loc.T("还原"), Loc.T("删除这个容器的尺寸设置，立即缩回原版尺寸（输入框也会回到原版数值）。"));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // 结果说明：当前套用状态（放不下等）或刚才操作的结果
            string status = Cheats.ContainerStatus.TryGetValue(key, out string st) ? st : null;
            string msg = rowMessage.TryGetValue(key, out string m) ? m : null;
            if (status != null || msg != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Space(34);
                GUILayout.Label(Ui.Col(status ?? msg, status != null ? Ui.Warn : Ui.Good), Ui.LabelSmall);
                if (status != null && Game.InRun && Ui.Btn(Loc.T("强制还原"), Loc.T("把超出原版范围的物品先拿出来，缩回原版后尽量放回这个箱子的空位；放不下的移到主背包（满了就放前柜台），不会丢失物品。"), Ui.ButtonDanger))
                    rowMessage[key] = Safe.Get(() => Cheats.ForceRevert(key), Loc.T("强制还原失败，详见日志"));
                GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
        }

        /// <summary>立即套用（size = null 表示还原）；清掉输入缓冲，让输入框显示真实结果。</summary>
        static void Commit(string key, Vector2Int? size)
        {
            pendingSize.Remove(key);
            GUI.FocusControl(null); // 取消输入框焦点，否则它会继续显示刚才打的字
            if (!Game.InRun)
            {
                if (size == null) Cheats.ContainerOverrides.Remove(key); else Cheats.ContainerOverrides[key] = size.Value;
                Cheats.SaveContainerOverrides();
                rowMessage[key] = size == null ? Loc.T("已清除设置（进入游戏后生效）") : Loc.T("已保存 ") + size.Value.x + "×" + size.Value.y + Loc.T("（进入游戏后生效）");
                return;
            }
            string r = Safe.Get(() => size == null ? Cheats.RevertNow(key) : Cheats.SetNow(key, size.Value), Loc.T("操作失败，详见日志"));
            if (r == null) rowMessage[key] = size == null ? Loc.T("已还原为原版尺寸") : Loc.T("已改为 ") + size.Value.x + "×" + size.Value.y;
            else rowMessage.Remove(key); // 失败原因由 ContainerStatus 那一行显示
        }
    }

    // ============================ 作弊开关 ============================
    public static class TabCheats
    {
        public static void Draw()
        {
            Ui.H1(Loc.T("作弊开关"));
            Ui.Para(Loc.T("开关会被记住（下次启动游戏仍有效）。每帧生效的开关在局内才起作用。"));
            Ui.BeginSection(Loc.T("经济"));
            Row(Cheats.CashFloor);
            if (Cheats.CashFloor) Ui.IntRow(Loc.T("资金下限"), Cheats.CashFloorValue, v => { Cheats.CashFloorValue = v; Cheats.SaveNumbers(); }, new Doc { Title = Loc.T("资金下限"), Desc = Loc.T("资金低于该值时自动补足。") }, "cash_floor", 100, 1000);
            Row(Cheats.NoRent);
            Row(Cheats.InfiniteBudget);
            Row(Cheats.AlwaysBargain);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("安保与风险"));
            Row(Cheats.NoEvidence); Row(Cheats.NoInspection); Row(Cheats.NeverRecognized); Row(Cheats.NoAug);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("生活"));
            Row(Cheats.NoWound); Row(Cheats.NoGarbage);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("运气"));
            Row(Cheats.ScratchJackpot);
            Ui.InfoRow(Loc.T("彩票操纵"), new[] { Loc.T("关闭"), Loc.T("开出我持有的第一张票"), Loc.T("开出指定号码") }[Mathf.Clamp(Cheats.LotteryRigMode, 0, 2)] + Loc.T("  （在「上帝视角→彩票」设置）"));
            Ui.EndSection();
            Ui.BeginSection(Loc.T("信息"));
            Row(Cheats.TruthTooltip);
            Row(Cheats.BargainTruth);
            Row(Cheats.ReqTooltip);
            Row(StatusHud.Enabled);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("格子高亮（直接画在游戏的背包/储物箱上）"), Loc.T("两类标记互不干扰：四角的彩色角标表示「和当前顾客/悬停物品的关系」；左上角带字的小方块表示「这件东西本身的问题」，一种问题一个。"));
            Row(Highlighter.WantHL); Row(Highlighter.RelatedHL); Row(Highlighter.DangerHL); Row(Highlighter.DangerOwnedHL);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("要标记哪些问题"), Loc.T("取消勾选的问题不画标记（物品卡片和提示框里仍会写出来）。"));
            Widgets.IssueLegend(true);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("当前锁定的数值（") + Locks.Count + Loc.T("）"), Loc.T("在任何数值行点 🔓 即可锁定。"));
            foreach (var kv in Locks.List().ToList())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(kv.Value, Ui.Value);
                if (GUILayout.Button(Loc.T("解锁"), Ui.ButtonSmall, GUILayout.Width(48))) Locks.Unlock(kv.Key);
                GUILayout.EndHorizontal();
            }
            if (Locks.Count > 0 && Ui.Btn(Loc.T("全部解锁"), null, Ui.ButtonDanger)) Locks.Clear();
            Ui.EndSection();
        }

        static void Row(Flag f)
        {
            GUILayout.BeginHorizontal();
            f.Set(Ui.Toggle(f, f.Label, f.Hint));
            GUILayout.Label(f.Hint, Ui.LabelSmall);
            GUILayout.EndHorizontal();
        }
    }

    // ============================ 高级字段 ============================
    public static class TabAdvanced
    {
        static int sub; static string filter = "";
        public static void Draw()
        {
            Ui.H1(Loc.T("高级字段（原始数据）"));
            Ui.Para(Loc.T("直接列出游戏对象的全部字段。有人工说明的显示中文名，其余显示原字段名（悬停查看）。每行可 🔓 锁定。修改剧情状态类字段可能导致剧情跳跃或卡住，请先记下原值。"));
            sub = Ui.Tabs(sub, new[] { Loc.T("玩家店铺 PlayerStore"), Loc.T("空间站 StoreStation"), Loc.T("安保 SecData"), Loc.T("健康 HealthData"), Loc.T("客流 StoreClientManager"), Loc.T("当前顾客 StoreClient"), Loc.T("难度 DifficultyRules") }, 4);
            filter = Widgets.Search("adv_filter", filter, Loc.T("按字段名或中文名过滤"));
            Ui.Sep();
            PlayerStore p = PlayerStore.Instance;
            switch (sub)
            {
                case 0: FieldEditor.Draw(p, typeof(PlayerStore).GetFields(), "PlayerStore", filter); break;
                case 1: FieldEditor.Draw(StoreStation.Instance, typeof(StoreStation).GetFields(), "StoreStation", filter); break;
                case 2: FieldEditor.Draw(p.secData, typeof(SecData).GetFields(), "SecData", filter); break;
                case 3: FieldEditor.Draw(p.healthData, typeof(HealthData).GetFields(), "HealthData", filter); break;
                case 4: FieldEditor.Draw(p.storeClientManager, typeof(StoreClientManager).GetFields(), "StoreClientManager", filter); break;
                case 5: if (Game.CurrentClient == null) Ui.Note(Loc.T("没有当前顾客。")); else FieldEditor.Draw(Game.CurrentClient, typeof(StoreClient).GetFields(), "StoreClient", filter); break;
                case 6: FieldEditor.Draw(Safe.Get(() => Difficulty.Rules), typeof(DifficultyRules).GetFields(), "DifficultyRules", filter); break;
            }
        }
    }

    // ============================ 日志与设置 ============================
    public static class TabSettings
    {
        static bool waitingKey, waitingHudKey; static Vector2 logScroll;
        public static void Draw()
        {
            Ui.H1(Loc.T("日志与设置"));
            Ui.BeginSection(Loc.T("界面"));
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("打开/关闭热键："), Ui.Label, GUILayout.Width(Ui.LabelWidth));
            if (GUILayout.Button(waitingKey ? Loc.T("请按下新按键…") : AdminHost.ToggleKey.ToString(), waitingKey ? Ui.ButtonPrimary : Ui.Button, GUILayout.Width(160))) waitingKey = true;
            Ui.Hint(Loc.T("热键"), Loc.T("点击后按下任意键作为新的开关热键（默认 F7）。避开 F8/F9（游戏开发者工具）。"));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (waitingKey && Event.current.type == EventType.KeyDown && Event.current.keyCode != KeyCode.None)
            {
                AdminHost.ToggleKey = Event.current.keyCode; Settings.SetInt("toggle_key", (int)AdminHost.ToggleKey); Settings.Save(); waitingKey = false; Event.current.Use();
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("局势提示小窗热键："), Ui.Label, GUILayout.Width(Ui.LabelWidth));
            if (GUILayout.Button(waitingHudKey ? Loc.T("请按下新按键…") : StatusHud.Key.ToString(), waitingHudKey ? Ui.ButtonPrimary : Ui.Button, GUILayout.Width(160))) waitingHudKey = true;
            Ui.Hint(Loc.T("热键"), Loc.T("显示/隐藏屏幕角落的局势提示小窗（默认 F6）。"));
            if (Ui.Btn(Loc.T("小窗回到左上角"), null, Ui.ButtonSmall)) { StatusHud.Rect.x = 12; StatusHud.Rect.y = 120; StatusHud.SavePos(); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (waitingHudKey && Event.current.type == EventType.KeyDown && Event.current.keyCode != KeyCode.None)
            {
                StatusHud.Key = Event.current.keyCode; Settings.SetInt("hud_key", (int)StatusHud.Key); Settings.Save(); waitingHudKey = false; Event.current.Use();
            }
            Ui.SliderRow(Loc.T("界面缩放（0=自动）"), AdminHost.Scale, 0, 2.5f, v => { AdminHost.Scale = v < 0.5f ? 0 : v; Settings.SetFloat("ui_scale", AdminHost.Scale); }, new Doc { Title = Loc.T("界面缩放"), Desc = Loc.T("0 = 按屏幕高度自动缩放（1080p = 1.0）。") }, "ui_scale", false);
            Ui.IntRow(Loc.T("字号"), AdminHost.FontSize, v => { AdminHost.FontSize = Mathf.Clamp(v, 10, 24); Settings.SetInt("font_size", AdminHost.FontSize); }, new Doc { Title = Loc.T("字号") }, "font_size", 1, 0, null, 10, 24);
            Ui.EndSection();
            Ui.BeginSection(Loc.T("缓存"));
            GUILayout.BeginHorizontal();
            if (Game.InRun && Ui.Btn(Loc.T("重建物品目录"), Loc.T("重新扫描所有物品（安装/更新其它 Mod 后使用）。"))) AdminHost.StartRoutine(ItemCatalog.Build());
            if (Game.InRun && Ui.Btn(Loc.T("重新分析顾客"), null)) { ClientCatalog.All = null; ClientCatalog.Analyze(); }
            if (Ui.Btn(Loc.T("恢复默认窗口位置"), null)) { Settings.SetFloat("win_x", 60); Settings.SetFloat("win_y", 40); Settings.SetFloat("win_w", 1180); Settings.SetFloat("win_h", 760); Log.Add(Loc.T("重启游戏后窗口恢复默认位置")); }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            Ui.EndSection();
            Ui.BeginSection(Loc.T("操作日志（") + Log.Lines.Count + Loc.T("）"));
            logScroll = GUILayout.BeginScrollView(logScroll, GUILayout.Height(320));
            for (int i = Log.Lines.Count - 1; i >= 0; i--) GUILayout.Label(Log.Lines[i], Ui.Mono);
            GUILayout.EndScrollView();
            Ui.EndSection();
        }
    }
}
