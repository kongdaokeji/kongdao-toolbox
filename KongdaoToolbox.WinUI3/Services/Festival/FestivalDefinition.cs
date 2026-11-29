namespace KongdaoToolbox.Services;

/// <summary>节日的日期来源：公历固定日，或农历「口语月序 + 日」（闰月自动跳过）。</summary>
public enum FestivalDateKind
{
    Solar,
    Lunar
}

/// <summary>全窗粒子风格。所有粒子都用 Composition 形状绘制，不产生 XAML 元素。</summary>
public enum FestivalParticleStyle
{
    None,
    RedPacket,
    Confetti
}

/// <summary>
/// 一个节日的静态定义。日期只描述起始日，展示窗口按
/// [Start - LeadDays, Start + LengthDays - 1 + TailDays] 展开。
/// </summary>
public sealed record FestivalDefinition(
    string Id,
    string Emoji,
    FestivalDateKind DateKind,
    int Month,
    int Day,
    int LengthDays,
    int LeadDays,
    int TailDays,
    int Priority,
    string AccentColor,
    FestivalParticleStyle ParticleStyle,
    string HeroEmoji,
    string PropEmoji)
{
    public bool IsRange => LengthDays > 1;
}

/// <summary>
/// 节日目录：覆盖全年主要传统节日与公历节日。
/// - 春节 / 元旦为「重点节日」：带粒子与彩蛋弹窗动作；
/// - 其余节日以徽章文案 + 静态装饰为主，粒子按节日取舍；
/// - 清明的公历日期在 4/4~4/6 间浮动，用三天窗口覆盖，避免固定写死某一天。
/// </summary>
public static class FestivalCatalog
{
    public const string Spring = "spring";
    public const string Lantern = "lantern";
    public const string Qingming = "qingming";
    public const string Labour = "labour";
    public const string Children = "children";
    public const string DragonBoat = "dragonboat";
    public const string Qixi = "qixi";
    public const string MidAutumn = "midautumn";
    public const string National = "national";
    public const string NewYear = "newyear";

    public static IReadOnlyList<FestivalDefinition> All { get; } =
    [
        // 春节：只在正日出现，不预热、不延长，避免整月都在过节。
        new(Spring, "🏮", FestivalDateKind.Lunar, 1, 1, 1, 0, 0, 100, "#C62828", FestivalParticleStyle.RedPacket, "🧧", "🏮"),
        // 元宵：春节收尾，灯笼装饰收个尾。
        new(Lantern, "🏮", FestivalDateKind.Lunar, 1, 15, 1, 0, 0, 90, "#E65100", FestivalParticleStyle.Confetti, "🥣", "🏮"),
        // 清明：安静节气，只用徽章与文案，不做粒子（4/4~4/6 浮动，三天窗口覆盖）。
        new(Qingming, "🌧️", FestivalDateKind.Solar, 4, 4, 3, 0, 0, 50, "#546E7A", FestivalParticleStyle.None, "🍃", "🌧️"),
        // 劳动节：三天窗口（5/1~5/3），装机人的一年一度劳模日。
        new(Labour, "🛠️", FestivalDateKind.Solar, 5, 1, 3, 0, 0, 40, "#2E7D32", FestivalParticleStyle.None, "🔧", "🛠️"),
        // 儿童节：彩带粒子 + 气球装饰，保持童心。
        new(Children, "🎈", FestivalDateKind.Solar, 6, 1, 1, 0, 0, 45, "#F06292", FestivalParticleStyle.Confetti, "🎈", "🍭"),
        // 端午：龙舟与粽香。
        new(DragonBoat, "🐉", FestivalDateKind.Lunar, 5, 5, 1, 0, 0, 70, "#00695C", FestivalParticleStyle.None, "🍙", "🐉"),
        // 七夕：粉紫彩带。
        new(Qixi, "💞", FestivalDateKind.Lunar, 7, 7, 1, 0, 0, 65, "#AD1457", FestivalParticleStyle.Confetti, "💞", "💞"),
        // 中秋：月圆人圆，月亮光晕装饰。
        new(MidAutumn, "🌕", FestivalDateKind.Lunar, 8, 15, 1, 0, 0, 80, "#F9A825", FestivalParticleStyle.None, "🥮", "🌕"),
        // 国庆：三天窗口（10/1~10/3），红金彩带。
        new(National, "🎆", FestivalDateKind.Solar, 10, 1, 3, 0, 0, 55, "#B71C1C", FestivalParticleStyle.Confetti, "🎆", "🎆"),
        // 元旦跨 12/31–1/1：前一天倒计时，后一天过年。
        new(NewYear, "🎊", FestivalDateKind.Solar, 12, 31, 2, 0, 0, 60, "#4527A0", FestivalParticleStyle.Confetti, "🎊", "🎆"),
    ];

    public static FestivalDefinition? Find(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : All.FirstOrDefault(d => d.Id.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase));
}
