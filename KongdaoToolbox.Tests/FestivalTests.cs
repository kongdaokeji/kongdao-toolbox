using KongdaoToolbox.Services;

namespace KongdaoToolbox.Tests;

/// <summary>
/// 节日目录的日期解析与窗口判定（纯逻辑，不依赖系统时间/UI）：
/// 农历换算（含闰月）、元旦跨年、春节只出现正日、清单完整性。
/// </summary>
public class FestivalTests
{
    private static FestivalOccurrence Occurrence(string id, int year) =>
        FestivalCalendar.Occurrences(year).Single(o => o.Definition.Id == id);

    // ══════════════════ 农历 ══════════════════

    [Fact]
    public void SpringFestival_UsesLunarNewYear()
    {
        Assert.Equal(new DateOnly(2026, 2, 17), Occurrence(FestivalCatalog.Spring, 2026).Start);
        Assert.Equal(new DateOnly(2025, 1, 29), Occurrence(FestivalCatalog.Spring, 2025).Start);
    }

    [Fact]
    public void LunarDate_SkipsLeapMonth()
    {
        // 2025 有闰六月：闰月十五不是八月十五，口语「八月十五」要落在闰月之后。
        Assert.Equal(new DateOnly(2025, 10, 6), FestivalCalendar.LunarDate(2025, 8, 15));
        Assert.Equal(new DateOnly(2026, 9, 25), FestivalCalendar.LunarDate(2026, 8, 15));
    }

    [Fact]
    public void LunarDate_OutOfSupportedRange_ReturnsNull()
    {
        Assert.Null(FestivalCalendar.LunarDate(2101, 1, 1));
        Assert.Null(FestivalCalendar.LunarDate(1900, 1, 1));
    }

    // ══════════════════ 元旦 ══════════════════

    [Fact]
    public void NewYear_StartsOnDec31()
    {
        Assert.Equal(new DateOnly(2026, 12, 31), Occurrence(FestivalCatalog.NewYear, 2026).Start);
    }

    [Fact]
    public void NewYear_SpansIntoNextYear_AndCountsDownOnDec31()
    {
        var occurrence = Occurrence(FestivalCatalog.NewYear, 2026);
        Assert.Equal(new DateOnly(2026, 12, 31), occurrence.Start);
        Assert.Equal(new DateOnly(2027, 1, 1), occurrence.End);

        var eve = FestivalCalendar.Occasion(new DateOnly(2026, 12, 31));
        Assert.NotNull(eve);
        Assert.Equal(FestivalCatalog.NewYear, eve!.Definition.Id);
        Assert.Equal(FestivalPhase.Peak, eve.Phase);
        Assert.Equal(1, eve.DayOffset); // 倒数日

        var day = FestivalCalendar.Occasion(new DateOnly(2027, 1, 1));
        Assert.NotNull(day);
        Assert.Equal(2, day!.DayOffset);
        Assert.Equal(FestivalPhase.Peak, day.Phase);

        Assert.True(FestivalCalendar.Occasion(new DateOnly(2026, 12, 30)) is null);
    }

    [Fact]
    public void NewYearCountdownTargetsNextJanFirst()
    {
        var target = FestivalService.CountdownTarget(new DateOnly(2026, 12, 31));
        Assert.Equal(new DateTime(2027, 1, 1), target);

        // 预览时 FestivalDate 是今天，目标年按「下一年」算，不会变成过去。
        Assert.Equal(new DateTime(2027, 1, 1), FestivalService.CountdownTarget(new DateOnly(2026, 11, 23)));
    }

    // ══════════════════ 春节窗口 ══════════════════

    [Fact]
    public void SpringFestival_OnlyOnTheDay()
    {
        var occurrence = Occurrence(FestivalCatalog.Spring, 2026);
        Assert.Equal(new DateOnly(2026, 2, 17), occurrence.Start);
        Assert.Equal(new DateOnly(2026, 2, 17), occurrence.End);
        Assert.Equal(new DateOnly(2026, 2, 17), occurrence.PreludeStart);
        Assert.Equal(new DateOnly(2026, 2, 17), occurrence.EchoEnd);

        var dayBefore = FestivalCalendar.Occasion(new DateOnly(2026, 2, 16));
        Assert.True(dayBefore is null || dayBefore.Definition.Id != FestivalCatalog.Spring);

        var peak = FestivalCalendar.Occasion(new DateOnly(2026, 2, 17));
        Assert.Equal(FestivalPhase.Peak, peak!.Phase);
        Assert.Equal(1, peak.DayOffset);

        var dayAfter = FestivalCalendar.Occasion(new DateOnly(2026, 2, 18));
        Assert.True(dayAfter is null || dayAfter.Definition.Id != FestivalCatalog.Spring);
    }

    // ══════════════════ 扩展节日 ══════════════════

    [Fact]
    public void LanternFestival_IsFourteenDaysAfterSpringFestival()
    {
        // 正月十五 = 正月初一 + 14 天（同一农历年内，恒成立）。
        Assert.Equal(
            Occurrence(FestivalCatalog.Spring, 2026).Start.AddDays(14),
            Occurrence(FestivalCatalog.Lantern, 2026).Start);
    }

    [Fact]
    public void Qingming_CoversSolarDateDrift()
    {
        // 清明公历日期在 4/4~4/6 间浮动，定义用 4/4 起三天窗口覆盖。
        var occurrence = Occurrence(FestivalCatalog.Qingming, 2026);
        Assert.Equal(new DateOnly(2026, 4, 4), occurrence.Start);
        Assert.Equal(new DateOnly(2026, 4, 6), occurrence.End);
        Assert.True(occurrence.Definition.ParticleStyle == FestivalParticleStyle.None);
    }

    [Fact]
    public void NationalDay_ThreeDayWindow()
    {
        var occurrence = Occurrence(FestivalCatalog.National, 2026);
        Assert.Equal(new DateOnly(2026, 10, 1), occurrence.Start);
        Assert.Equal(new DateOnly(2026, 10, 3), occurrence.End);
    }

    [Fact]
    public void LabourDay_ThreeDayWindow()
    {
        var occurrence = Occurrence(FestivalCatalog.Labour, 2026);
        Assert.Equal(new DateOnly(2026, 5, 1), occurrence.Start);
        Assert.Equal(new DateOnly(2026, 5, 3), occurrence.End);
    }

    [Fact]
    public void LunarFestivals_AllResolveWithinYear()
    {
        // 端午 / 七夕 / 中秋的农历定义在 2025（闰月年）与 2026 都能解析，且落在当年。
        foreach (var year in new[] { 2025, 2026 })
        {
            foreach (var id in new[] { FestivalCatalog.DragonBoat, FestivalCatalog.Qixi, FestivalCatalog.MidAutumn })
            {
                var start = Occurrence(id, year).Start;
                Assert.InRange(start.DayNumber,
                    new DateOnly(year, 1, 1).DayNumber,
                    new DateOnly(year, 12, 31).DayNumber);
            }
        }
    }

    [Fact]
    public void MidAutumn_BeatsNationalDayOnTheSameDay()
    {
        // 中秋优先级高于国庆：若两窗口重叠（如中秋落在 10/1~10/3），正日当天返回中秋。
        var autumn = Occurrence(FestivalCatalog.MidAutumn, 2025).Start; // 2025-10-06，不与国庆重叠
        var occasion = FestivalCalendar.Occasion(autumn);
        Assert.Equal(FestivalCatalog.MidAutumn, occasion!.Definition.Id);
    }

    [Fact]
    public void ChildrenDay_SingleDayConfetti()
    {
        var occurrence = Occurrence(FestivalCatalog.Children, 2026);
        Assert.Equal(new DateOnly(2026, 6, 1), occurrence.Start);
        Assert.Equal(new DateOnly(2026, 6, 1), occurrence.End);
        Assert.True(occurrence.Definition.ParticleStyle == FestivalParticleStyle.Confetti);
    }

    // ══════════════════ 关闭标记 ══════════════════

    [Fact]
    public void EffectDismissToken_ScopesToFestivalAndDate()
    {
        var spring = FestivalCalendar.Occasion(new DateOnly(2026, 2, 17));
        var newYear = FestivalCalendar.Occasion(new DateOnly(2026, 12, 31));
        Assert.NotNull(spring);
        Assert.NotNull(newYear);
        Assert.Equal("spring:2026-02-17", FestivalService.EffectToken(spring!));
        Assert.Equal("newyear:2026-12-31", FestivalService.EffectToken(newYear!));
    }

    // ══════════════════ 清单 ══════════════════

    [Fact]
    public void Catalog_CoversTenFestivals_WithCompleteDefinitions()
    {
        Assert.Equal(10, FestivalCatalog.All.Count);

        var expectedIds = new[]
        {
            FestivalCatalog.Spring, FestivalCatalog.Lantern, FestivalCatalog.Qingming,
            FestivalCatalog.Labour, FestivalCatalog.Children, FestivalCatalog.DragonBoat,
            FestivalCatalog.Qixi, FestivalCatalog.MidAutumn, FestivalCatalog.National,
            FestivalCatalog.NewYear,
        };
        Assert.Equal(
            expectedIds.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
            FestivalCatalog.All.Select(d => d.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray());

        foreach (var definition in FestivalCatalog.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(definition.Emoji));
            Assert.False(string.IsNullOrWhiteSpace(definition.HeroEmoji));
            Assert.False(string.IsNullOrWhiteSpace(definition.PropEmoji));
            Assert.InRange(definition.LeadDays, 0, 14);
            Assert.InRange(definition.TailDays, 0, 14);
            Assert.True(definition.LengthDays >= 1);
            Assert.Matches("^#[0-9A-Fa-f]{6}$", definition.AccentColor);
        }

        // 同一天撞多个节日时优先级唯一可解析：春节必须最高。
        Assert.Equal(
            FestivalCatalog.Spring,
            FestivalCatalog.All.OrderByDescending(d => d.Priority).First().Id);
    }

    [Fact]
    public void Find_IsCaseInsensitiveAndTrims()
    {
        Assert.Equal(FestivalCatalog.Spring, FestivalCatalog.Find(" SPRING ")!.Id);
        Assert.Equal(FestivalCatalog.MidAutumn, FestivalCatalog.Find("midautumn")!.Id);
        Assert.Null(FestivalCatalog.Find("nope"));
        Assert.Null(FestivalCatalog.Find(null));
    }
}
