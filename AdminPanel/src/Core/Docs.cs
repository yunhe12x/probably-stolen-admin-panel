using System.Collections.Generic;
using System.Text;

namespace AdminPanel
{
    public class Doc
    {
        public string Title;     // 中文名
        public string Desc;      // 它是什么
        public string Effect;    // 调大/调小会怎样
        public string Vanilla;   // 原版默认（普通难度）
        public string Risk;      // 注意事项

        public string Describe()
        {
            StringBuilder sb = new StringBuilder();
            if (!string.IsNullOrEmpty(Desc)) sb.Append(Loc.T(Desc));
            if (!string.IsNullOrEmpty(Effect)) sb.Append(Loc.T("\n影响：")).Append(Loc.T(Effect));
            if (!string.IsNullOrEmpty(Vanilla)) sb.Append(Loc.T("\n原版默认：")).Append(Loc.T(Vanilla));
            if (!string.IsNullOrEmpty(Risk)) sb.Append(Loc.T("\n<color=#ff9a6a>注意：")).Append(Loc.T(Risk)).Append("</color>");
            return sb.ToString();
        }
    }

    /// <summary>人工整理的字段说明库，键为 "类型.字段"。来源：反编译代码中该字段的实际用途。</summary>
    public static class Docs
    {
        static readonly Dictionary<string, Doc> map = new Dictionary<string, Doc>();

        public static Doc Get(string key) { map.TryGetValue(key, out Doc d); return d; }
        public static bool Has(string key) => map.ContainsKey(key);

        static void D(string key, string title, string desc, string effect = null, string vanilla = null, string risk = null)
        { map[key] = new Doc { Title = title, Desc = desc, Effect = effect, Vanilla = vanilla, Risk = risk }; }

        static string DR => Loc.T("难度四档（舒适/普通/困难/挑战）：");

        static Docs()
        {
            // ================= 难度规则 DifficultyRules =================
            D("DifficultyRules.retailMarkup", Loc.T("零售加价 %"), Loc.T("你把东西卖给顾客时，标价在物品价值基础上自动加的百分比（PlayerStore.retailMarkup 开店时由此初始化）。"), Loc.T("越高卖得越贵、赚得越多；0 = 原价出售。"), "15", DR + "20 / 15 / 0 / 0");
            D("DifficultyRules.rentIncreaseMultiplier", Loc.T("房租涨幅倍率"), Loc.T("每次交房租后，下一期房租 = 本期 × 该倍率。"), Loc.T("1.0 = 房租永不上涨；越大涨得越快。"), "1.05", DR + "1.025 / 1.05 / 1.1 / 1.1");
            D("DifficultyRules.landlordGraceOwnedAtStart", Loc.T("开局拥有房东宽限"), Loc.T("开局是否已拥有网络升级 LANDLORD_GRACE（房租可以缓交一次）。"), Loc.T("开 = 交不起房租时有一次缓冲。"), Loc.T("是"), Loc.T("只在开局初始化服务时读取，游戏中途改无效"));
            D("DifficultyRules.powerCostMultiplier", Loc.T("电费倍率"), Loc.T("每晚电费 =（天数/10 + 5）× 该倍率。"), Loc.T("越大每晚扣的电费越多。"), "1", DR + "1 / 1 / 2 / 2");
            D("DifficultyRules.insuranceCostMultiplier", Loc.T("保险费倍率"), Loc.T("每晚保险服务费的倍率。"), Loc.T("越大保险越贵。"), "1", DR + "1 / 1 / 2 / 3");
            D("DifficultyRules.startPowerCostBonus", Loc.T("开局电费附加"), Loc.T("开局时电力服务基础费用额外增加的数值。"), null, "0", Loc.T("仅开局生效"));
            D("DifficultyRules.startJanitorialCostBonus", Loc.T("开局清洁费附加"), Loc.T("开局时清洁服务基础费用额外增加的数值。"), null, "0", Loc.T("仅开局生效"));
            D("DifficultyRules.startInsuranceCostBonus", Loc.T("开局保险费附加"), Loc.T("开局时保险服务基础费用额外增加的数值。"), null, "0", Loc.T("仅开局生效"));
            D("DifficultyRules.appraisalJoinCostMultiplier", Loc.T("鉴定公会入会费倍率"), Loc.T("加入鉴定公会的费用 = 85 × 该倍率。"), null, "1");
            D("DifficultyRules.vendorPermitFee", Loc.T("摊贩许可证费用"), Loc.T("购买营业/摊贩许可证（business permit）要付的钱。"), Loc.T("越低越容易合法经营。"), "1500", DR + "500 / 1500 / 2000 / 3000");
            D("DifficultyRules.newCustomerDiscount", Loc.T("新客户折扣 %"), Loc.T("某些首次合作的供应/卖家给你的进货折扣（物品特征'新客户'的降价幅度）。"), Loc.T("越大进货越便宜。"), "75");
            D("DifficultyRules.upgradePriceMultiplier", Loc.T("升级价格倍率"), Loc.T("地下网络（Wild Network）升级的价格倍率。"), Loc.T("<1 更便宜，>1 更贵。"), "1.0", DR + "1 / 1 / 1.5 / 2");
            D("DifficultyRules.inventorMarkup", Loc.T("发明家加价 %"), Loc.T("向发明家（Inventor）购买商品时的额外加价。"), Loc.T("越大越贵。"), "15");
            D("DifficultyRules.supplierMarkupMultiplier", Loc.T("供应商加价倍率"), Loc.T("供应商商品加价百分比的乘数。"), Loc.T("越大进货越贵。"), "1.0", DR + "1 / 1 / 2 / 3");
            D("DifficultyRules.retiredSupplierMarkup", Loc.T("退休供应商加价 %"), Loc.T("老供应商退休后替代来源的额外加价。"), null, "15");
            D("DifficultyRules.merchantDiscount", Loc.T("商人回收折价 %"), Loc.T("商人类客户向你收货时压价的幅度（也会出现在对话中）。"), Loc.T("越大你卖给商人越亏。"), "15");
            D("DifficultyRules.scalperMarkupBase", Loc.T("黄牛基础加价 %"), Loc.T("黄牛（Scalper）卖给你东西的基础加价。"), null, "15");
            D("DifficultyRules.scalperMarkupPerDay", Loc.T("黄牛每日加价 %"), Loc.T("黄牛加价随天数增加的速度：加价 = 基础 + 每日值 × 天数。"), null, "1.0");
            D("DifficultyRules.propertyBasePrice", Loc.T("店铺产权基础价"), Loc.T("买下店铺产权（不再交房租）的基础价格。"), Loc.T("越低越早能买下店铺。"), "12000", DR + "12000 / 12000 / 24000 / 36000");
            D("DifficultyRules.propertyPriceIncreasePerDay", Loc.T("产权每日涨价"), Loc.T("第 50 天后，每天店铺价格上涨的数值。"), null, "50");
            D("DifficultyRules.propertyPriceIncreaseCap", Loc.T("产权涨价上限"), Loc.T("店铺价格累计上涨的最大值。"), null, "5000");
            D("DifficultyRules.mortgageInterestRate", Loc.T("按揭利率 %"), Loc.T("用按揭买店铺时的总利率（高利贷剧情里也会引用）。"), Loc.T("越高每周还款越多。"), "50");
            D("DifficultyRules.mortgageWeeks", Loc.T("按揭周数"), Loc.T("按揭分期的周数。"), Loc.T("越多每周还得越少但总时长越长。"), "12");
            D("DifficultyRules.mortgageDownPaymentShare", Loc.T("按揭首付比例"), Loc.T("首付 = 店价 × 该比例（向下取整到 500）。"), null, "0.15");
            D("DifficultyRules.reputationGainMultiplier", Loc.T("声望获取倍率"), Loc.T("所有势力声望'增加'时乘以此倍率。"), Loc.T("越大涨声望越快。"), "1.0", DR + "1.5 / 1 / 0.75 / 0.5");
            D("DifficultyRules.reputationLossMultiplier", Loc.T("声望损失倍率"), Loc.T("所有势力声望'减少'时乘以此倍率。"), Loc.T("越小越不容易掉声望（0 = 永不掉）。"), "1.0", DR + "0.5 / 1 / 1.25 / 2");
            D("DifficultyRules.appraisalProgressGainMultiplier", Loc.T("鉴定经验获取倍率"), Loc.T("鉴定师等级进度增加时的倍率。"), null, "1.0");
            D("DifficultyRules.appraisalProgressLossMultiplier", Loc.T("鉴定经验损失倍率"), Loc.T("鉴定出错扣进度时的倍率。"), null, "1.0");
            D("DifficultyRules.tradeFavorRate", Loc.T("交易换人情比例"), Loc.T("每笔交易按原价的该比例给你'地下网络人情点（wildFavor）'。"), Loc.T("越大越快攒人情买升级；0 = 交易不给人情。"), "0.05");
            D("DifficultyRules.wildServiceFavorRefund", Loc.T("服务费返还人情比例"), Loc.T("夜间服务费的该比例会以人情点返还。"), null, "0.5");
            D("DifficultyRules.networkIntroFavor", Loc.T("加入网络赠送人情"), Loc.T("剧情介绍加入地下网络时一次性赠送的人情点。"), null, "200");
            D("DifficultyRules.augKillPresenceDrop", Loc.T("击杀改造人降低威胁"), Loc.T("每击杀一名改造人（Aug），Aug 威胁度（augPresence）降低的数值。"), null, "25");
            D("DifficultyRules.augLeftAlivePresenceRise", Loc.T("放走改造人增加威胁"), Loc.T("改造人离开未被处理时 Aug 威胁度上升值。"), null, "10");
            D("DifficultyRules.augWarning", Loc.T("改造人出现预警"), Loc.T("是否在 Aug 即将出现时给出提示。"), null, Loc.T("是"));
            D("DifficultyRules.augGameOverAtFullPresence", Loc.T("威胁满即游戏结束"), Loc.T("Aug 威胁度达到 100 时是否直接 Game Over。"), Loc.T("关 = 不会因 Aug 威胁失败。"), Loc.T("否"));
            D("DifficultyRules.wildBailout", Loc.T("地下网络救济"), Loc.T("资金持续下滑时，地下网络是否会出手救济一次。"), null, Loc.T("是"));
            D("DifficultyRules.wildReminders", Loc.T("地下网络提醒"), Loc.T("是否显示地下网络的各种提醒客户。"), null, Loc.T("是"));
            D("DifficultyRules.displayCaseTip", Loc.T("橱窗提示"), Loc.T("是否显示橱窗摆放时机提示。"), null, Loc.T("是"));
            D("DifficultyRules.eventEndCountdown", Loc.T("事件结束倒计时"), Loc.T("报纸/新闻里是否显示事件剩余天数。"), null, Loc.T("是"));

            // ================= PlayerStore 玩家店铺 =================
            D("PlayerStore.playerCash", Loc.T("资金（信用点）"), Loc.T("你当前持有的现金。"), Loc.T("直接决定能否进货、交房租、买升级。"), null, Loc.T("设为负数可能触发破产流程"));
            D("PlayerStore.wildFavor", Loc.T("地下网络人情点"), Loc.T("地下网络（Wild Network）的货币，用于解锁网络升级。"), Loc.T("越多可购买越多网络升级。"));
            D("PlayerStore.dayUntilRent", Loc.T("距下次交房租天数"), Loc.T("倒计时到 0 时房东来收租。"), Loc.T("调大 = 推迟收租；锁定可实现永不交租。"));
            D("PlayerStore.rentValue", Loc.T("本期房租"), Loc.T("下次交租金额，每次交租后按难度涨幅倍率上涨。"), Loc.T("调小直接减少房租支出。"));
            D("PlayerStore.temporaryRent", Loc.T("临时房租调整"), Loc.T("临时性的房租附加/减免值。"));
            D("PlayerStore.startingRent", Loc.T("初始房租"), Loc.T("开局时的房租基数。"), null, "200");
            D("PlayerStore.dayUntilLoan", Loc.T("距还贷天数"), Loc.T("高利贷/贷款的还款倒计时。"));
            D("PlayerStore.loanValue", Loc.T("欠款金额"), Loc.T("当前需要偿还的贷款金额。"), Loc.T("设为 0 = 无欠款。"));
            D("PlayerStore.retailMarkup", Loc.T("零售加价 %（当前店铺）"), Loc.T("卖给顾客时自动加价的百分比，开店时由难度规则初始化，可单独修改。"), Loc.T("越高卖价越高。"), "15");
            D("PlayerStore.contrabandMarkupLow", Loc.T("违禁品加价（低级）%"), Loc.T("卖低级违禁品时的额外加价（顾客接受走私溢价）。"), null, "35");
            D("PlayerStore.contrabandMarkupMid", Loc.T("违禁品加价（中级）%"), null, null, "70");
            D("PlayerStore.contrabandMarkupHigh", Loc.T("违禁品加价（高级）%"), null, null, "100");
            D("PlayerStore.contrabandMarkupCritial", Loc.T("违禁品加价（极高）%"), null, null, "150");
            D("PlayerStore.baseStoreAttractiveness", Loc.T("店铺基础吸引力"), Loc.T("决定每天普通顾客数量和富裕顾客出现概率（200/250/500 分档多来顾客，400/650 档出现富人）。"), Loc.T("越高客流越大、预算越高。"), "250");
            D("PlayerStore.projectorAttractivenessBonus", Loc.T("投影仪吸引力加成"), Loc.T("投影仪类设备提供的额外吸引力。"));
            D("PlayerStore.dealMakerBargainBonus", Loc.T("交易机讲价加成"), Loc.T("Deal Maker 机器提供的讲价成功率加成（直接加到加价成功率%）。"), Loc.T("越高讨价还价越容易成功。"));
            D("PlayerStore.garbageLevel", Loc.T("垃圾等级"), Loc.T("店内垃圾累积程度，影响观感/吸引力。"), Loc.T("设 0 = 干净。"));
            D("PlayerStore.isPowerOn", Loc.T("店铺通电"), Loc.T("是否有电。断电时机器停止工作。"));
            D("PlayerStore.dayWithoutInsurance", Loc.T("无保险天数"), Loc.T("连续没有保险的天数，影响被盗/损失处理。"));
            D("PlayerStore.foreclosePercentage", Loc.T("法拍比例 %"), Loc.T("无力偿还时被没收资产的比例。"), null, "50");
            D("PlayerStore.contrabandFinePercentage", Loc.T("违禁品罚款比例 %"), Loc.T("被查到违禁品时罚款占其价值的比例。"), null, "25");
            D("PlayerStore.wrongfulReportCount", Loc.T("错误举报次数"), Loc.T("你错误举报无辜顾客的次数，每 5 天自动 -1。达到上限会有惩罚。"));
            D("PlayerStore.wrongfulReportMax", Loc.T("错误举报上限"), Loc.T("错误举报次数达到该值时触发惩罚。"), null, "5");
            D("PlayerStore.odinBudget", Loc.T("Odin 预算"), Loc.T("剧情角色 Odin 的预算。"), null, "350");
            D("PlayerStore.appraiserLevel", Loc.T("鉴定师等级"), Loc.T("鉴定公会等级，决定能接的鉴定委托。"));
            D("PlayerStore.appraisalProgress", Loc.T("鉴定进度"), Loc.T("当前鉴定师等级的经验进度。"));
            D("PlayerStore.augPresence", Loc.T("改造人威胁度"), Loc.T("Aug（伪装改造人）的威胁值 0-100，满值在高难度会 Game Over。"), Loc.T("设 0 最安全。"));
            D("PlayerStore.nextAugSpawnDay", Loc.T("下次改造人出现日"), Loc.T("Aug 下一次出现的游戏日（-1 = 未安排）。"));
            D("PlayerStore.isAugIntroduced", Loc.T("改造人剧情已开启"), null);
            D("PlayerStore.isAugEnded", Loc.T("改造人剧情已结束"), null);
            D("PlayerStore.currentLotteryEdition", Loc.T("当前彩票期号"), Loc.T("当前彩票的期号，每次开奖 +1。"));
            D("PlayerStore.currentWinningLotteryNumber", Loc.T("上期中奖号码"), Loc.T("最近一次开奖的号码（空格分隔 6 个数）。"));
            D("PlayerStore.visitLeftTonight", Loc.T("今晚剩余外出次数"), Loc.T("夜间（Afterhours）还能去几个地点。"), Loc.T("调大可一晚多次外出。"));
            D("PlayerStore.scavengingAttempts", Loc.T("拾荒次数"), Loc.T("已进行的拾荒次数。"));
            D("PlayerStore.isVendingMachineUnlocked", Loc.T("自动售货机已解锁"), Loc.T("是否已解锁店外自动售货机。"));
            D("PlayerStore.isVendingFountainUnlocked", Loc.T("饮水机已解锁"), Loc.T("是否已解锁售水机。"));
            D("PlayerStore.isShootingUnlocked", Loc.T("可开枪（霰弹枪）"), Loc.T("是否已解锁对顾客开枪的能力（处理改造人）。"));
            D("PlayerStore.hasBusinessPermit", Loc.T("持有营业许可证"), Loc.T("是否持有营业许可证，没有时安保可能以无证经营记罪。"));
            D("PlayerStore.IsPropertyPaid", Loc.T("店铺产权已付清"), Loc.T("是否已拥有店铺产权（不用交房租）。"));
            D("PlayerStore.isPayingMortgage", Loc.T("正在还按揭"), null);
            D("PlayerStore.mortgageWeekLeft", Loc.T("按揭剩余周数"), null);
            D("PlayerStore.mortgageWeeklyPayment", Loc.T("按揭每周还款"), null);
            D("PlayerStore.cartelRequiredCount", Loc.T("卡特尔需求数量"), Loc.T("卡特尔开局剧情要求交付的货物数量。"), null, "10");
            D("PlayerStore.cartelRequiredPurity", Loc.T("卡特尔需求纯度"), Loc.T("卡特尔要求的毒品纯度。"), null, "40");
            D("PlayerStore.devMode", Loc.T("开发者模式标志"), Loc.T("游戏内部开发者模式标志，影响部分调试显示。"), null, Loc.T("否"));
            D("PlayerStore.endlessMode", Loc.T("无尽模式"), Loc.T("是否为无尽模式。"));
            D("PlayerStore.tutorialEnable", Loc.T("启用教程"), null);
            D("PlayerStore.enableStoryClient", Loc.T("启用剧情客人"), Loc.T("关闭后剧情角色不会再来。"));
            D("PlayerStore.cinematicMode", Loc.T("电影模式"), Loc.T("隐藏部分 UI 用于录制。"));
            D("PlayerStore.isSecurityAlarmActive", Loc.T("安保警报激活"), null);
            D("PlayerStore.isVandalized", Loc.T("店铺被破坏"), Loc.T("是否处于被破坏状态。"));
            D("PlayerStore.daySinceLastVandalism", Loc.T("距上次被破坏天数"), null);
            D("PlayerStore.vendingMislabelCount", Loc.T("售货机错标次数"), Loc.T("售货机错误标签的累计次数（会累积欺诈罪）。"));
            D("PlayerStore.lockAllFlag", Loc.T("全局锁定计数"), Loc.T("UI 锁定计数（剧情演出时 >0）。"), null, null, Loc.T("卡住时可改回 0 解锁，平时不要改"));

            // ================= StoreStation 空间站 =================
            D("StoreStation.dayCounter", Loc.T("当前游戏天数"), Loc.T("已经营的天数，大量逻辑依据它（客人解锁、物价、房产价格）。"), Loc.T("改大可提前解锁后期内容，但会跳过剧情节点。"), null, Loc.T("大幅修改可能打乱剧情触发"));
            D("StoreStation.order", Loc.T("空间站秩序"), Loc.T("空间站整体秩序值。"), null, "80");
            D("StoreStation.traffic", Loc.T("空间站人流"), Loc.T("空间站人流量。"), null, "100");
            D("StoreStation.happiness", Loc.T("空间站幸福度"), null, null, "80");
            D("StoreStation.todayGutterflowPurity", Loc.T("今日沟水纯度"), Loc.T("今日 Gutterflow 水龙头的水纯度（×0.01%）。"), null, "8000-8999");
            D("StoreStation.todayRustwaterPurity", Loc.T("今日锈水纯度"), Loc.T("今日 Rustwater 水龙头的水纯度。"), null, "9000-9150");

            // ================= SecData 安保 =================
            D("SecData.evidenceLevel", Loc.T("证据等级 %"), Loc.T("安保对你掌握的证据程度 0-100。越高越容易被派警官、判刑。"), Loc.T("设 0 = 安保毫无证据；锁定 0 = 永不被抓。"));
            D("SecData.recommendedAction", Loc.T("建议处置等级"), Loc.T("安保根据罪行给出的建议行动等级。"));
            D("SecData.assignedCaseOfficer", Loc.T("负责警官"), Loc.T("当前负责你案件的警官。"));
            D("SecData.dirtyWaterTracker", Loc.T("售脏水累计 mL"), Loc.T("卖出脏水的累计量，达到阈值会收到警告/罪行。"));
            D("SecData.mislabeledWaterTracker", Loc.T("错标水累计 mL"), null);
            D("SecData.badChemTrackerFraud", Loc.T("劣质化学品欺诈值"), null);
            D("SecData.badChemTrackerEndangerment", Loc.T("劣质化学品危害值"), null);
            D("SecData.bribeTracker", Loc.T("贿赂累计"), null);
            D("SecData.badAmmoTracker", Loc.T("劣质弹药累计"), null);
            D("SecData.endangermentItemTracker", Loc.T("危险物品累计"), null);
            D("SecData.state", Loc.T("安保案件状态"), Loc.T("内部状态机：0 正常，其它值表示调查/派员等阶段。"), null, null, Loc.T("随意修改可能导致剧情卡住"));

            // ================= HealthData 健康 =================
            D("HealthData.woundState", Loc.T("伤势等级"), Loc.T("0 = 健康，≥5 = 重伤（影响行动）。"), Loc.T("设 0 = 痊愈。"));
            D("HealthData.isWoundStable", Loc.T("伤势稳定"), Loc.T("不稳定时每晚可能恶化。"));
            D("HealthData.isWoundedFresh", Loc.T("新伤"), null);
            D("HealthData.luck", Loc.T("幸运值"), Loc.T("影响彩票/刮刮乐/部分随机事件。>0 增加额外抽取次数（每 100 点多抽 1 次取最好）。"), Loc.T("越高运气越好。"));
            D("HealthData.liquidLuckDaysLeft", Loc.T("液体幸运剩余天数"), Loc.T("液体幸运药剂的剩余生效天数。"));
            D("HealthData.daysSinceNicotineConsumption", Loc.T("距上次吸烟天数"), Loc.T("有尼古丁成瘾时，超过 3 天出现戒断减益，20 天痊愈。"));
            D("HealthData.daysSinceAlcoholConsumption", Loc.T("距上次饮酒天数"), Loc.T("同上（酒精成瘾）。"));
            D("HealthData.daysSinceNarcoticConsumption", Loc.T("距上次用药天数"), Loc.T("同上（毒品成瘾）。"));
            D("HealthData.daysSinceNarcoticRelief", Loc.T("距上次缓解天数"), Loc.T("999 = 无缓解。"));
            D("HealthData.daysSinceSentinelInjection", Loc.T("距哨兵注射天数"), null);
            D("HealthData.sentinelPool", Loc.T("哨兵剂量池"), null);
            D("HealthData.wentToAfterhoursLastNight", Loc.T("昨晚外出"), null);

            // ================= StoreClientManager 客流 =================
            D("StoreClientManager.daySinceInspection", Loc.T("距上次检查天数"), null);
            D("StoreClientManager.dayUntilInspection", Loc.T("距下次安保检查天数"), Loc.T("倒计时到 0 时安保检查员上门。"), Loc.T("调大推迟检查；锁定 = 永不检查。"));
            D("StoreClientManager.isTodayWantedQueued", Loc.T("今日已排通缉犯"), null);
            D("StoreClientManager.daySinceWantedWasQueued", Loc.T("距上次通缉犯天数"), Loc.T("通缉犯出现概率 = 4% + 每天 2%，16 天必出。"));
            D("StoreClientManager.daySinceInformationClient", Loc.T("距上次情报商天数"), null);
            D("StoreClientManager.secretAdmirerDaysWithoutGift", Loc.T("神秘爱慕者未送礼天数"), null);
            D("StoreClientManager.wildBailoutGiven", Loc.T("已获网络救济"), null);

            // ================= StoreClient 顾客 =================
            D("StoreClient.clientCash", Loc.T("顾客现金"), Loc.T("顾客手上的现金（部分类型使用）。"));
            D("StoreClient.buyPriceModifier", Loc.T("买入价修正 %"), Loc.T("玩家从顾客处买入物品时的价格修正。"));
            D("StoreClient.sellPriceModifier", Loc.T("出售价修正 %"), Loc.T("顾客的 sellPriceModifier 原始字段。实际售价以柜台显示为准。"));
            D("StoreClient.clientImpatience", Loc.T("不耐烦度"), Loc.T("越高越快离开。"));
            D("StoreClient.reportReward", Loc.T("举报奖励"), Loc.T("举报该顾客（通缉犯）可得的奖励。"));
            D("StoreClient.reputationPenalty", Loc.T("举报声望惩罚"), null);
            D("StoreClient.isWanted", Loc.T("是通缉犯"), Loc.T("该顾客是否是通缉犯（可举报领赏）。"));
            D("StoreClient.isAug", Loc.T("是改造人"), Loc.T("伪装的改造人（Aug），会带来危险。"));
            D("StoreClient.augTier", Loc.T("改造人等级"), Loc.T("1-4，越高越危险。"));
            D("StoreClient.isSecurity", Loc.T("是安保人员"), null);
            D("StoreClient.dismissable", Loc.T("可打发走"), null);
            D("StoreClient.arrestable", Loc.T("可被逮捕"), null);
            D("StoreClient.alwaysRejectBadBargain", Loc.T("总是拒绝讲价"), Loc.T("开 = 任何加价都会失败。"));
            D("StoreClient.staysAfterFailedBargain", Loc.T("讲价失败不离开"), Loc.T("开 = 讲价失败也不会生气离开。"));
            D("StoreClient.isRequireVariety", Loc.T("要求多样性"), Loc.T("开 = 同类物品只买一次。"));
            D("StoreClient.isMultiBuyDisabled", Loc.T("禁止批量购买"), null);
            D("StoreClient.chargesContrabandMarkup", Loc.T("接受违禁品溢价"), null);
            D("StoreClient.acceptRetailMarkup", Loc.T("接受零售加价"), null);
            D("StoreClient.noAcceptingContraband", Loc.T("不收违禁品"), null);
            D("StoreClient.tradeReputationMultiplier", Loc.T("交易声望倍率"), Loc.T("与此顾客交易获得的势力声望倍率。"));
            D("StoreClient.wholesaleDiscount", Loc.T("批发折扣 %"), Loc.T("批发卖家给的折扣（负数 = 降价）。"));
            D("StoreClient.cooldown", Loc.T("冷却天数"), Loc.T("此类顾客再次出现前的冷却。"));

            // ================= StoreReputation 势力 =================
            D("StoreReputation.amount", Loc.T("声望值"), Loc.T("范围 −200 至 +200，可直接输入小数。各项势力特性的阈值见下方列表。"), Loc.T("越高越友好，买卖价格与特殊顾客都更好。"));
            D("StoreReputation.strength", Loc.T("势力实力"), Loc.T("每天会累加到影响力上。"));
            D("StoreReputation.influence", Loc.T("势力影响力"), Loc.T("势力行动的资源。"));
            D("StoreReputation.maxInfluence", Loc.T("影响力上限"), null);
            D("StoreReputation.actionCooldown", Loc.T("势力行动冷却"), Loc.T("每天 -1，为 0 时势力可以采取行动。"));
            D("StoreReputation.repLossMultiplier", Loc.T("声望损失倍率（该势力）"), Loc.T("此势力专属的掉声望倍率（黑市原版 1.5）。"));

            // ================= StoreEvent 事件 =================
            D("StoreEvent.duration", Loc.T("剩余天数"), Loc.T("事件还会持续的天数。"));
            D("StoreEvent.cooldown", Loc.T("冷却天数"), Loc.T("事件结束后多久内不会再次出现。"));
            D("StoreEvent.civilUnrestMod", Loc.T("社会动荡修正"), null);
            D("StoreEvent.secPowerMod", Loc.T("安保实力修正"), null);
            D("StoreEvent.revPowerMod", Loc.T("革命军实力修正"), null);
            D("StoreEvent.bmPowerMod", Loc.T("黑市实力修正"), null);
            D("StoreEvent.isLockDown", Loc.T("封锁"), Loc.T("开 = 空间站封锁（部分事件/客人被阻止）。"));
        }
    }
}
