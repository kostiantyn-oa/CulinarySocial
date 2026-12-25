using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Options;
using CulinarySocial.Application.Common.Time;
using CulinarySocial.Application.Features.Studio.Stats;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CulinarySocial.Application.Features.Admin;

/// <param name="Total">Усього на сайті зараз</param>
/// <param name="Current">Нових за останні 7 днів</param>
/// <param name="Previous">Нових за попередні 7 днів</param>
public sealed record MetricDto(int Total, int Current, int Previous);

public sealed record DashboardDayDto(DateOnly Date, int Users, int Recipes, int Discussions, int Views);

/// <param name="CallsToday">Звернення до OpenRouter сьогодні</param>
/// <param name="WeekRequests">Усі запити до помічника за тиждень, разом із кешем і тестовими</param>
public sealed record DashboardAssistantDto(bool Enabled, bool IsMock, int CallsToday, int GlobalDailyLimit, int WeekRequests);

/// <param name="ActiveUsers">Скільки людей заходили на сайт за тиждень</param>
/// <param name="Daily">Discussions — відгуки й коментарі разом</param>
public sealed record AdminDashboardDto(
    DateOnly From, DateOnly To, MetricDto Users, MetricDto Recipes, MetricDto Reviews, int ActiveUsers, int PreviousActiveUsers,
    IReadOnlyList<DashboardDayDto> Daily, DashboardAssistantDto Assistant);

/// <summary>GET /api/admin/dashboard — головне про сайт за тиждень.</summary>
public sealed record GetAdminDashboardQuery : IRequest<AdminDashboardDto>;

internal sealed class GetAdminDashboardQueryHandler(
    IApplicationDbContext db, IOptionsSnapshot<AssistantOptions> options, TimeProvider timeProvider)
    : IRequestHandler<GetAdminDashboardQuery, AdminDashboardDto>
{
    private const int Days = 7;

    public async Task<AdminDashboardDto> Handle(GetAdminDashboardQuery request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var period = StatsPeriod.Last(Days, KyivTime.DateOf(now));
        var (start, previousStart, from) = (KyivTime.StartOf(period.From), KyivTime.StartOf(period.PreviousFrom), period.From);

        var users = db.Users.AsNoTracking().Where(u => u.Status != UserStatus.Deactivated);
        var recipes = db.Recipes.AsNoTracking().Where(r => r.Status == RecipeStatus.Published);
        var reviews = db.Reviews.AsNoTracking();
        var comments = db.Comments.AsNoTracking().Where(c => !c.IsDeleted && !c.IsHidden);

        // Дні визначаємо за Києвом, тому за тиждень читаємо самі дати, а не групуємо в БД
        var newUsers = await users.Where(u => u.CreatedAt >= start).Select(u => u.CreatedAt).ToListAsync(cancellationToken);
        var newRecipes = await recipes.Where(r => r.PublishedAt >= start).Select(r => r.PublishedAt!.Value).ToListAsync(cancellationToken);
        var newReviews = await reviews.Where(r => r.CreatedAt >= start).Select(r => r.CreatedAt).ToListAsync(cancellationToken);
        var newComments = await comments.Where(c => c.CreatedAt >= start).Select(c => c.CreatedAt).ToListAsync(cancellationToken);
        var views = await db.RecipeDailyStats.AsNoTracking().Where(s => s.Date >= from)
            .GroupBy(s => s.Date).Select(g => new { Date = g.Key, Views = g.Sum(s => s.Views) })
            .ToDictionaryAsync(g => g.Date, g => g.Views, cancellationToken);

        var (usersByDay, recipesByDay, discussionsByDay) = (CountByDay(newUsers), CountByDay(newRecipes), CountByDay(newReviews.Concat(newComments)));
        var daily = Enumerable.Range(0, Days).Select(i => from.AddDays(i))
            .Select(d => new DashboardDayDto(
                d, usersByDay.GetValueOrDefault(d), recipesByDay.GetValueOrDefault(d), discussionsByDay.GetValueOrDefault(d), views.GetValueOrDefault(d)))
            .ToList();

        var assistant = options.Value;
        return new AdminDashboardDto(
            period.From, period.To,
            new MetricDto(
                await users.CountAsync(cancellationToken), newUsers.Count,
                await users.CountAsync(u => u.CreatedAt >= previousStart && u.CreatedAt < start, cancellationToken)),
            new MetricDto(
                await recipes.CountAsync(cancellationToken), newRecipes.Count,
                await recipes.CountAsync(r => r.PublishedAt >= previousStart && r.PublishedAt < start, cancellationToken)),
            new MetricDto(
                await reviews.CountAsync(cancellationToken), newReviews.Count,
                await reviews.CountAsync(r => r.CreatedAt >= previousStart && r.CreatedAt < start, cancellationToken)),
            await CountActiveAsync(start, null, cancellationToken),
            await CountActiveAsync(previousStart, start, cancellationToken),
            daily,
            new DashboardAssistantDto(
                assistant.Enabled, assistant.Provider == AssistantProvider.Fake,
                await AiUsage.CallsTodayAsync(db, now, cancellationToken), assistant.GlobalDailyLimit,
                await db.AiRequestLogs.CountAsync(l => l.CreatedAt >= start, cancellationToken)));
    }

    /// <summary>Сесія оновлюється щонайменше раз на 15 хвилин роботи, тож свіжий refresh-токен — ознака, що людина була на сайті.</summary>
    private Task<int> CountActiveAsync(DateTimeOffset from, DateTimeOffset? to, CancellationToken cancellationToken)
        => db.RefreshTokens.AsNoTracking().Where(t => t.CreatedAt >= from && (to == null || t.CreatedAt < to))
            .Select(t => t.UserId).Distinct().CountAsync(cancellationToken);

    private static Dictionary<DateOnly, int> CountByDay(IEnumerable<DateTimeOffset> moments)
        => moments.CountBy(KyivTime.DateOf).ToDictionary();
}
