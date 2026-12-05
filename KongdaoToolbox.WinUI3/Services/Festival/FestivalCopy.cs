using Windows.UI;

namespace KongdaoToolbox.Services;

/// <summary>
/// 全部节日的文案与祝福语。放在代码里而不是 resw：文案成对出现（中/英），
/// 且需要按「正日 / 倒数」变化，集中在一处更容易保持语气一致。
/// 语言判定沿用现有做法（LocalizationService.CurrentLanguage）。
/// </summary>
public static class FestivalCopy
{
    private static bool En => !LocalizationService.CurrentLanguage.StartsWith("zh", StringComparison.OrdinalIgnoreCase);

    private static string Pick(string zh, string en) => En ? en : zh;

    /// <summary>单个节日的成套文案。祝福语为 [中文, 英文] 对。</summary>
    private sealed record FestStrings(
        string NameZh, string NameEn,
        string PreludeZh, string PreludeEn,
        string PeakZh, string PeakEn,
        string EchoZh, string EchoEn,
        string SplashZh, string SplashEn,
        string TitleZh, string TitleEn,
        string BodyZh, string BodyEn,
        string ActionZh, string ActionEn,
        string[][] Blessings);

    private static readonly Dictionary<string, FestStrings> Strings = new()
    {
        [FestivalCatalog.Spring] = new(
            "春节", "Spring Festival",
            "年味渐浓，红包已经备好啦", "The new year is coming — red envelopes are ready.",
            "新春快乐，愿你今年的帧数稳如老狗", "Happy Spring Festival! May your frame rates stay rock steady.",
            "年还没过完，再摸两天鱼", "The celebration isn't over — sneak in a couple more days.",
            "正在点亮新春氛围…", "Lighting up the Spring Festival…",
            "🏮 新春快乐", "🏮 Happy Spring Festival",
            "新的一年，愿你的机器比去年更能扛。抽一句祝福带走。", "A new year — may your rig carry more than last year. Draw a blessing to take with you.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「愿你的显卡永不花屏」", "“May your GPU never artifact.”"],
                ["「愿你的 CPU 永远不降频」", "“May your CPU never throttle.”"],
                ["「硬盘不响，风扇不吵，帧数不掉」", "“Quiet drives, quiet fans, steady frames.”"],
                ["「新的一年，装机一次点亮」", "“May every new build POST on the first try.”"],
                ["「愿你的电脑比你更耐用」", "“May your PC outlast you.”"],
            ]),

        [FestivalCatalog.Lantern] = new(
            "元宵节", "Lantern Festival",
            "汤圆快下锅了", "The tangyuan are almost ready.",
            "元宵快乐，愿你今晚的灯都比平时亮", "Happy Lantern Festival — may every lantern shine brighter tonight.",
            "年算是过完了，收拾心情开工吧", "The new year season wraps up — back to work with a full stomach.",
            "正在煮汤圆…", "Cooking tangyuan…",
            "🏮 元宵快乐", "🏮 Happy Lantern Festival",
            "正月十五闹元宵。抽一句祝福，也顺便来颗汤圆。", "Lantern Festival is here. Draw a blessing — and grab a tangyuan while you're at it.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「愿你的数据像汤圆一样圆圆满满」", "“May your data be as complete as tangyuan.”"],
                ["「愿你的内存条永远不闹脾气」", "“May your RAM sticks never throw a tantrum.”"],
                ["「灯亮，屏亮，机箱里也亮」", "“Bright lanterns, bright screens, bright RGB.”"],
            ]),

        [FestivalCatalog.Qingming] = new(
            "清明", "Qingming Festival",
            "细雨纷纷，清明将至", "A gentle drizzle — Qingming approaches.",
            "清明时节，愿逝者安息，生者前行", "On Qingming, may the departed rest and the living carry on.",
            "春光正好，记得出门走走", "Spring is at its best — remember to step outside.",
            "正在整理春日的雨…", "Tidying up the spring drizzle…",
            "🌧️ 清明", "🌧️ Qingming Festival",
            "清明时节雨纷纷。愿平安常伴，也愿你的机器一直稳定。", "Rain falls on Qingming. Stay safe — and may your machine stay just as steady.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「愿平安与你同在」", "“May peace be with you.”"],
                ["「愿你的电源永远稳定输出」", "“May your PSU deliver steady power.”"],
                ["「春雨洗尘，系统无尘」", "“Spring rain washes the dust — may your system stay dust-free.”"],
            ]),

        [FestivalCatalog.Labour] = new(
            "劳动节", "Labour Day",
            "五一小长假要来了", "The May Day break is coming.",
            "劳动节快乐，劳模们辛苦了", "Happy Labour Day to all the hard workers.",
            "假期收尾，休息也是生产力", "The break winds down — rest is productivity too.",
            "正在给工具们放小假…", "Giving the tools a short break…",
            "🛠️ 劳动节快乐", "🛠️ Happy Labour Day",
            "致敬每一位折腾电脑的劳模。抽一句祝福，犒劳一下自己。", "To everyone who keeps their rig running — draw a blessing and treat yourself.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「愿你的劳动都有回报」", "“May your hard work pay off.”"],
                ["「愿你的散热永远压得住」", "“May your cooling always keep up.”"],
                ["「螺丝不滑丝，理线不打结」", "“No stripped screws, no tangled cables.”"],
            ]),

        [FestivalCatalog.Children] = new(
            "儿童节", "Children's Day",
            "六一要到啦", "Children's Day is coming.",
            "儿童节快乐，愿你永葆好奇心", "Happy Children's Day — may your curiosity never fade.",
            "童心未泯，折腾不止", "Young at heart, tinkering forever.",
            "正在吹气球…", "Blowing up balloons…",
            "🎈 儿童节快乐", "🎈 Happy Children's Day",
            "每个装机的人，心里都住着一个拆过家电的小孩。抽一句祝福。", "Everyone who builds PCs once took apart a home appliance as a kid. Draw a blessing.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「愿你像小孩一样，永远敢拆敢装」", "“Stay bold like a kid — keep taking things apart and putting them back.”"],
                ["「愿你的机箱永远装得下新的想法」", "“May your case always have room for new ideas.”"],
                ["「愿你的第一台电脑永远亮着」", "“May your first PC shine forever.”"],
            ]),

        [FestivalCatalog.DragonBoat] = new(
            "端午节", "Dragon Boat Festival",
            "粽叶飘香，端午将至", "Zongzi season is near.",
            "端午安康，愿你乘风破浪", "A safe and happy Dragon Boat Festival — may you ride the waves.",
            "粽子吃了，劲也攒够了", "Zongzi eaten — strength recharged.",
            "正在给龙舟鼓劲…", "Cheering on the dragon boats…",
            "🐉 端午安康", "🐉 Happy Dragon Boat Festival",
            "端午安康。愿你的机器乘风破浪，也愿你吃粽不粘牙。", "A safe Dragon Boat Festival — may your rig ride the waves, and your zongzi never stick.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「端午安康，运行常稳」", "“Safe festival, stable runs.”"],
                ["「愿你的网速像龙舟一样快」", "“May your network be as fast as a dragon boat.”"],
                ["「甜咸粽子都好吃，稳定压倒一切」", "“Sweet or salty zongzi — stability wins either way.”"],
            ]),

        [FestivalCatalog.Qixi] = new(
            "七夕", "Qixi Festival",
            "鹊桥要搭起来了", "The magpie bridge is almost ready.",
            "七夕快乐，愿你的设备也能连得上心仪的 Wi-Fi", "Happy Qixi — may your devices always pair on the first try.",
            "鹊桥散了，心意留下了", "The bridge fades, the feeling stays.",
            "正在搭鹊桥…", "Building the magpie bridge…",
            "💞 七夕快乐", "💞 Happy Qixi Festival",
            "七夕快乐。愿你的蓝牙秒连、信号满格，与心仪的一切永不掉线。", "Happy Qixi — instant Bluetooth pairing, full bars, and no dropped connections with the ones you love.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「愿你的连接永不断线」", "“May your connections never drop.”"],
                ["「愿配对一次成功，感情长长久久」", "“May every pairing succeed on the first try — and last.”"],
                ["「信号满格，心意满格」", "“Full bars for signal, full bars for love.”"],
            ]),

        [FestivalCatalog.MidAutumn] = new(
            "中秋节", "Mid-Autumn Festival",
            "月亮快圆了", "The moon is almost full.",
            "中秋快乐，月圆人圆屏幕也圆", "Happy Mid-Autumn Festival — may the moon, the family, and your screen be perfectly round.",
            "月饼吃完了，月亮还亮着", "Mooncakes gone, moon still bright.",
            "正在给月亮抛光…", "Polishing the moon…",
            "🌕 中秋快乐", "🌕 Happy Mid-Autumn Festival",
            "月圆人团圆。愿你的机器散热如秋风般安静。", "A full moon and a full house — may your rig hum as quietly as an autumn breeze.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「月圆之夜，系统零崩溃」", "“Under the full moon — zero crashes.”"],
                ["「愿你的风扇静如月夜」", "“May your fans hum as quietly as a moonlit night.”"],
                ["「人月两团圆，硬件零故障」", "“Reunion under the moon — zero hardware faults.”"],
            ]),

        [FestivalCatalog.National] = new(
            "国庆节", "National Day",
            "黄金周要来了", "The Golden Week is coming.",
            "国庆快乐，愿山河无恙，机器无恙", "Happy National Day — may the land and your machines both be well.",
            "假期余额不足，干劲拉满", "Holiday balance running low — motivation running high.",
            "正在挂起红灯笼…", "Hanging up the red lanterns…",
            "🎆 国庆快乐", "🎆 Happy National Day",
            "国庆快乐。愿山河无恙，愿你的机器也一路长虹。", "Happy National Day — may the land prosper, and may your rig run like a champ.",
            "抽一句祝福", "Draw a blessing",
            [
                ["「愿山河无恙，硬件长虹」", "“May the land prosper and the hardware run long.”"],
                ["「愿你的开机速度一路领先」", "“May your boot times lead the pack.”"],
                ["「七天假期，零蓝屏」", "“Seven days off, zero bluescreens.”"],
            ]),

        [FestivalCatalog.NewYear] = new(
            "元旦", "New Year's Day",
            "今晚一起倒数，烟花已经备好", "Countdown tonight — fireworks are ready.",
            "今晚一起倒数，烟花已经备好", "Countdown tonight — fireworks are ready.",
            "新的一年，继续折腾", "A new year — keep tinkering.",
            "正在准备跨年倒数…", "Getting the countdown ready…",
            "🎊 元旦快乐", "🎊 Happy New Year's Day",
            "一年过去了。要不要放一场烟花迎接新年？", "Another year gone. Let's welcome the new one with fireworks.",
            "放烟花", "Fireworks",
            [
                ["「烟花已经升空了。」", "“Fireworks are up.”"],
            ]),
    };

    private static FestStrings For(string id) =>
        Strings.TryGetValue(id, out var value) ? value : Strings[FestivalCatalog.Spring];

    public static string Name(FestivalDefinition definition)
    {
        var s = For(definition.Id);
        return Pick(s.NameZh, s.NameEn);
    }

    public static string Greeting(FestivalOccasion occasion)
    {
        var s = For(occasion.Definition.Id);
        return occasion.Phase switch
        {
            FestivalPhase.Prelude => Pick(s.PreludeZh, s.PreludeEn),
            FestivalPhase.Peak => Pick(s.PeakZh, s.PeakEn),
            _ => Pick(s.EchoZh, s.EchoEn),
        };
    }

    public static string Splash(FestivalDefinition definition)
    {
        var s = For(definition.Id);
        return Pick(s.SplashZh, s.SplashEn);
    }

    public static string Badge(FestivalOccasion occasion)
    {
        var name = Name(occasion.Definition);
        return occasion.Phase switch
        {
            FestivalPhase.Prelude => En
                ? $"{name} · {Math.Abs(occasion.DayOffset)} days to go"
                : $"{name} · 还有 {Math.Abs(occasion.DayOffset)} 天",
            FestivalPhase.Peak => En
                ? $"{name} · Day {occasion.DayOffset}"
                : $"{name} · 第 {occasion.DayOffset} 天",
            _ => En
                ? $"{name} · afterglow {occasion.DayOffset}"
                : $"{name} · 余韵 {occasion.DayOffset} 天",
        };
    }

    public static string Countdown(int targetYear, TimeSpan span)
    {
        var hours = (int)Math.Floor(span.TotalHours);
        return En
            ? $"{hours:00}:{span.Minutes:00}:{span.Seconds:00} until {targetYear}"
            : $"距 {targetYear} 年还有 {hours:00}:{span.Minutes:00}:{span.Seconds:00}";
    }

    public static string DialogTitle(FestivalOccasion occasion)
    {
        var s = For(occasion.Definition.Id);
        return Pick(s.TitleZh, s.TitleEn);
    }

    public static string DialogBody(FestivalDefinition definition)
    {
        var s = For(definition.Id);
        return Pick(s.BodyZh, s.BodyEn);
    }

    public static string ActionLabel(FestivalDefinition definition)
    {
        var s = For(definition.Id);
        return Pick(s.ActionZh, s.ActionEn);
    }

    public static string ActionResult(FestivalDefinition definition, int index)
    {
        var s = For(definition.Id);
        var blessings = s.Blessings;
        var row = blessings[Math.Abs(index) % blessings.Length];
        return Pick(row[0], row[1]);
    }

    public static string AcceptButton() => Pick("收下祝福", "Keep it");

    public static string CloseButton() => Pick("下次再说", "Maybe later");

    public static Color AccentColor(FestivalDefinition definition)
    {
        var hex = definition.AccentColor.TrimStart('#');
        try
        {
            if (hex.Length == 6)
            {
                return Color.FromArgb(
                    255,
                    Convert.ToByte(hex[..2], 16),
                    Convert.ToByte(hex.Substring(2, 2), 16),
                    Convert.ToByte(hex.Substring(4, 2), 16));
            }
        }
        catch
        {
        }
        return Color.FromArgb(255, 198, 40, 40);
    }
}
