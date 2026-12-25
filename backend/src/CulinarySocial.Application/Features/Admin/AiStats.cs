using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Application.Common.Time;
using CulinarySocial.Application.Features.Studio.Stats;
using CulinarySocial.Domain.Assistant;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Admin;

/// <param name="Answers">Відповіді ШІ (з мережі або тестові)</param>
/// <param name="FromCache">Готові відповіді з кешу: квоти не витрачають</param>
public sealed record AiDayDto(DateOnly Date, int Answers, int FromCache, int Failed);

public sealed record AiTypeStatsDto(AiRequestType Type, int Answers, int FromCache, int Failed, int Positive, int Negative);

/// <param name="Mock">Скільки з відповідей — тестового режиму</param>
/// <param name="AverageMs">Середній час відповіді справжнього ШІ; null — таких відповідей не було</param>
/// <param name="Users">Скільки різних людей користувалися помічником</param>
/// <param name="CallsToday">Звернення до OpenRouter сьогодні (за UTC, як і квота) — порівняти з GlobalDailyLimit</param>
public sealed record AiStatsDto(
    int Days, DateOnly From, DateOnly To, int Answers, int FromCache, int Failed, int Mock, int Tokens, int? AverageMs, int Positive, int Negative,
    int Users, int CallsToday, int GlobalDailyLimit, IReadOnlyList<AiDayDto> Daily, IReadOnlyList<AiTypeStatsDto> ByType);

/// <summary>GET /api/admin/ai-stats?days=7|30|90</summary>
public sealed record GetAiStatsQuery(int Days = 7) : IRequest<AiStatsDto>;

public sealed class GetAiStatsQueryValidator : AbstractValidator<GetAiStatsQuery>
{
    public GetAiStatsQueryValidator()
        => RuleFor(x => x.Days).Must(d => StatsPeriod.AllowedDays.Contains(d)).WithMessage("Період — 7, 30 або 90 днів.");
}

/// <summary>Рядок журналу — рівно ті поля, що потрібні для підрахунку.</summary>
internal sealed record AiLogRow(
    Guid Id, Guid UserId, AiRequestType Type, AiRequestStatus Status, bool CacheHit, bool IsMock, int Tokens, int DurationMs, DateTimeOffset CreatedAt)
{
    public bool IsAnswer => Status == AiRequestStatus.Success && !CacheHit;
    public bool IsFailed => Status != AiRequestStatus.Success;
}

internal sealed class GetAiStatsQueryHandler(IApplicationDbContext db, IOptionsSnapshot<AssistantOptions> options, TimeProvider timeProvider)
    : IRequestHandler<GetAiStatsQuery, AiStatsDto>
{
    public async Task<AiStatsDto> Handle(GetAiStatsQuery request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var period = StatsPeriod.Last(request.Days, KyivTime.DateOf(now));
        var start = KyivTime.StartOf(period.From);

        // Рахуємо в пам'яті: рядків небагато (їх обмежують денні ліміти), а день треба визначати за Києвом
        var rows = await db.AiRequestLogs.AsNoTracking().Where(l => l.CreatedAt >= start)
            .Select(l => new AiLogRow(l.Id, l.UserId, l.Type, l.Status, l.CacheHit, l.IsMock, l.Tokens, l.DurationMs, l.CreatedAt))
            .ToListAsync(cancellationToken);
        var feedback = await db.AiFeedbacks.AsNoTracking()
            .Where(f => db.AiRequestLogs.Any(l => l.Id == f.AiRequestLogId && l.CreatedAt >= start))
            .ToDictionaryAsync(f => f.AiRequestLogId, f => f.IsPositive, cancellationToken);

        return Build(
            period, rows, feedback, await AiUsage.CallsTodayAsync(db, now, cancellationToken), options.Value.GlobalDailyLimit);
    }

    internal static AiStatsDto Build(
        StatsPeriod period, IReadOnlyCollection<AiLogRow> rows, IReadOnlyDictionary<Guid, bool> feedback, int callsToday, int globalLimit)
    {
        var byDate = rows.ToLookup(r => KyivTime.DateOf(r.CreatedAt));
        var daily = Enumerable.Range(0, period.Days).Select(i => period.From.AddDays(i))
            .Select(date => new AiDayDto(
                date, byDate[date].Count(r => r.IsAnswer), byDate[date].Count(r => r.CacheHit), byDate[date].Count(r => r.IsFailed)))
            .ToList();
        var byType = rows.GroupBy(r => r.Type)
            .Select(g => new AiTypeStatsDto(
                g.Key, g.Count(r => r.IsAnswer), g.Count(r => r.CacheHit), g.Count(r => r.IsFailed), CountFeedback(g, true), CountFeedback(g, false)))
            .OrderByDescending(t => t.Answers + t.FromCache + t.Failed).ThenBy(t => t.Type)
            .ToList();
        var real = rows.Where(r => r.IsAnswer && !r.IsMock).ToList();

        return new AiStatsDto(
            period.Days, period.From, period.To,
            rows.Count(r => r.IsAnswer), rows.Count(r => r.CacheHit), rows.Count(r => r.IsFailed), rows.Count(r => r.IsAnswer && r.IsMock),
            rows.Sum(r => r.Tokens), real.Count == 0 ? null : (int)real.Average(r => r.DurationMs),
            CountFeedback(rows, true), CountFeedback(rows, false),
            rows.Select(r => r.UserId).Distinct().Count(), callsToday, globalLimit, daily, byType);

        int CountFeedback(IEnumerable<AiLogRow> source, bool positive)
            => source.Count(r => feedback.TryGetValue(r.Id, out var value) && value == positive);
    }
}

/// <summary>Витрата добової квоти — та сама формула, що й у AssistantQuota.</summary>
internal static class AiUsage
{
    public static Task<int> CallsTodayAsync(IApplicationDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var dayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        return db.AiRequestLogs.Where(l => l.CreatedAt >= dayStart && !l.IsMock).SumAsync(l => l.Attempts, cancellationToken);
    }
}
