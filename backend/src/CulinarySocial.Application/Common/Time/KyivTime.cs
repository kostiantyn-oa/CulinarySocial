namespace CulinarySocial.Application.Common.Time;

/// <summary>Календарний день за Києвом: у БД час зберігається в UTC, а «сьогодні» для авторів — київське.</summary>
public static class KyivTime
{
    public static readonly TimeZoneInfo Zone =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Kyiv", out var zone) ? zone : TimeZoneInfo.Utc;

    public static DateOnly DateOf(DateTimeOffset moment) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, Zone).DateTime);

    /// <summary>Початок дня в UTC. Зміщення своє для кожної дати: влітку +3, взимку +2.</summary>
    public static DateTimeOffset StartOf(DateOnly date)
    {
        var local = date.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(local, Zone.GetUtcOffset(local)).ToUniversalTime();
    }
}
