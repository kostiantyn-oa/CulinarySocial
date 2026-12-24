using CulinarySocial.Application.Common.Time;
using CulinarySocial.Application.Features.Studio.Stats;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Studio;

public sealed class StatsPeriodTests
{
    private static readonly DateOnly Today = new(2026, 12, 24);

    [Fact]
    public void Period_IncludesToday()
    {
        var period = StatsPeriod.Last(7, Today);
        period.From.ShouldBe(new DateOnly(2026, 12, 18));
        period.To.ShouldBe(Today);
        period.PreviousFrom.ShouldBe(new DateOnly(2026, 12, 11));
    }

    [Fact]
    public void Build_FillsMissingDays_AndSplitsPeriods()
    {
        var (daily, current, previous) = StatsPeriod.Last(7, Today).Build(
        [
            new(Today, 5, 1, 0),
            new(Today.AddDays(-6), 2, 0, 1), // перший день поточного періоду
            new(Today.AddDays(-7), 10, 3, 2), // останній день попереднього
        ]);

        daily.Count.ShouldBe(7);
        daily[0].ShouldBe(new DailyActivityDto(Today.AddDays(-6), 2, 0, 1));
        daily[1].ShouldBe(new DailyActivityDto(Today.AddDays(-5), 0, 0, 0));
        current.ShouldBe(new ActivityTotalsDto(7, 1, 1));
        previous.ShouldBe(new ActivityTotalsDto(10, 3, 2));
    }

    [Theory]
    [InlineData("2026-12-24T21:59:00Z", "2026-12-24")] // зима: UTC+2
    [InlineData("2026-12-24T22:00:00Z", "2026-12-25")]
    [InlineData("2026-07-01T21:00:00Z", "2026-07-02")] // літо: UTC+3
    public void KyivDay_ChangesAtLocalMidnight(string moment, string expected)
        => KyivTime.DateOf(DateTimeOffset.Parse(moment)).ShouldBe(DateOnly.Parse(expected));

    [Fact]
    public void KyivDay_StartIsUtc_WithSeasonalOffset()
    {
        KyivTime.StartOf(new DateOnly(2026, 12, 25)).ShouldBe(new DateTimeOffset(2026, 12, 24, 22, 0, 0, TimeSpan.Zero));
        KyivTime.StartOf(new DateOnly(2026, 7, 2)).ShouldBe(new DateTimeOffset(2026, 7, 1, 21, 0, 0, TimeSpan.Zero));
        KyivTime.StartOf(new DateOnly(2026, 7, 2)).Offset.ShouldBe(TimeSpan.Zero);
    }
}
