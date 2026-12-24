namespace CulinarySocial.Application.Features.Studio.Stats;

/// <summary>Активність за день; дні без подій теж присутні — нулями.</summary>
public sealed record DailyActivityDto(DateOnly Date, int Views, int Likes, int Saves);

public sealed record ActivityTotalsDto(int Views, int Likes, int Saves);

/// <summary>Період графіка — останні Days днів разом із сьогоднішнім — і такий самий попередній для порівняння.</summary>
public sealed record StatsPeriod(DateOnly From, DateOnly To, int Days)
{
    public static readonly IReadOnlyList<int> AllowedDays = [7, 30, 90];

    public DateOnly PreviousFrom => From.AddDays(-Days);

    public static StatsPeriod Last(int days, DateOnly today) => new(today.AddDays(1 - days), today, days);

    /// <summary>Рядки БД (лише дні з подіями) → суцільний ряд для графіка й дві суми.</summary>
    public (IReadOnlyList<DailyActivityDto> Daily, ActivityTotalsDto Current, ActivityTotalsDto Previous) Build(
        IReadOnlyCollection<DailyActivityDto> rows)
    {
        var byDate = rows.ToDictionary(r => r.Date);
        var daily = Enumerable.Range(0, Days)
            .Select(i => From.AddDays(i))
            .Select(date => byDate.GetValueOrDefault(date) ?? new DailyActivityDto(date, 0, 0, 0))
            .ToList();
        return (daily, Sum(daily), Sum(rows.Where(r => r.Date >= PreviousFrom && r.Date < From)));
    }

    private static ActivityTotalsDto Sum(IEnumerable<DailyActivityDto> rows)
        => rows.Aggregate(new ActivityTotalsDto(0, 0, 0), (t, r) => new(t.Views + r.Views, t.Likes + r.Likes, t.Saves + r.Saves));
}
