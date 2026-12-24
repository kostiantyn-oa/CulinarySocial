using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Time;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Studio.Stats;

public sealed record RecipeStatsRowDto(Guid Id, string Slug, string Title, MediaRefDto? Cover, int Views, int Likes, int Saves);

/// <param name="Previous">Такий самий попередній період — для «більше / менше, ніж раніше»</param>
/// <param name="Recipes">Рецепти з активністю за період, за спаданням переглядів</param>
public sealed record StudioStatsDto(
    int Days,
    DateOnly From,
    DateOnly To,
    ActivityTotalsDto Current,
    ActivityTotalsDto Previous,
    int FollowersCount,
    int NewFollowers,
    int PreviousNewFollowers,
    IReadOnlyList<DailyActivityDto> Daily,
    IReadOnlyList<RecipeStatsRowDto> Recipes);

public sealed record RecipeStatsDto(
    Guid Id, string Slug, string Title, int Days, ActivityTotalsDto Current, ActivityTotalsDto Previous, IReadOnlyList<DailyActivityDto> Daily);

/// <summary>GET /api/studio/stats?days=7|30|90 — усі мої рецепти разом (лише кухар).</summary>
public sealed record GetStudioStatsQuery(int Days) : IRequest<StudioStatsDto>;

/// <summary>GET /api/studio/stats/recipes/{id}?days= — один рецепт.</summary>
public sealed record GetRecipeStatsQuery(Guid RecipeId, int Days) : IRequest<RecipeStatsDto>;

public sealed class GetStudioStatsQueryValidator : AbstractValidator<GetStudioStatsQuery>
{
    public GetStudioStatsQueryValidator()
        => RuleFor(x => x.Days).Must(d => StatsPeriod.AllowedDays.Contains(d)).WithMessage("Період — 7, 30 або 90 днів.");
}

public sealed class GetRecipeStatsQueryValidator : AbstractValidator<GetRecipeStatsQuery>
{
    public GetRecipeStatsQueryValidator()
        => RuleFor(x => x.Days).Must(d => StatsPeriod.AllowedDays.Contains(d)).WithMessage("Період — 7, 30 або 90 днів.");
}

internal sealed class StudioStatsHandler(
    IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader, TimeProvider timeProvider)
    : IRequestHandler<GetStudioStatsQuery, StudioStatsDto>, IRequestHandler<GetRecipeStatsQuery, RecipeStatsDto>
{
    public async Task<StudioStatsDto> Handle(GetStudioStatsQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var period = StatsPeriod.Last(request.Days, KyivTime.DateOf(timeProvider.GetUtcNow()));
        var (from, previousFrom) = (period.From, period.PreviousFrom);
        var stats = db.RecipeDailyStats.AsNoTracking()
            .Where(s => s.Date >= previousFrom && db.Recipes.Any(r => r.Id == s.RecipeId && r.AuthorId == me));

        var days = await stats
            .GroupBy(s => s.Date)
            .Select(g => new { Date = g.Key, Views = g.Sum(s => s.Views), Likes = g.Sum(s => s.Likes), Saves = g.Sum(s => s.Saves) })
            .ToListAsync(cancellationToken);
        var (daily, current, previous) = period.Build(days.Select(d => new DailyActivityDto(d.Date, d.Views, d.Likes, d.Saves)).ToList());

        var followers = db.Follows.AsNoTracking().Where(f => f.FolloweeId == me);
        var (start, previousStart) = (KyivTime.StartOf(from), KyivTime.StartOf(previousFrom));

        return new StudioStatsDto(
            period.Days, period.From, period.To, current, previous,
            await followers.CountAsync(cancellationToken),
            await followers.CountAsync(f => f.CreatedAt >= start, cancellationToken),
            await followers.CountAsync(f => f.CreatedAt >= previousStart && f.CreatedAt < start, cancellationToken),
            daily,
            await LoadRecipesAsync(stats.Where(s => s.Date >= from), cancellationToken));
    }

    private async Task<IReadOnlyList<RecipeStatsRowDto>> LoadRecipesAsync(
        IQueryable<RecipeDailyStats> stats, CancellationToken cancellationToken)
    {
        var rows = await stats
            .GroupBy(s => s.RecipeId)
            .Select(g => new { RecipeId = g.Key, Views = g.Sum(s => s.Views), Likes = g.Sum(s => s.Likes), Saves = g.Sum(s => s.Saves) })
            .ToListAsync(cancellationToken);
        var ordered = rows.Where(r => r.Views + r.Likes + r.Saves > 0)
            .OrderByDescending(r => r.Views).ThenByDescending(r => r.Likes + r.Saves)
            .ToDictionary(r => r.RecipeId);

        var cards = await loader.LoadAsync(ordered.Keys.ToList(), cancellationToken);
        return cards.Select(c => new RecipeStatsRowDto(
            c.Id, c.Slug, c.Title, c.Cover, ordered[c.Id].Views, ordered[c.Id].Likes, ordered[c.Id].Saves)).ToList();
    }

    public async Task<RecipeStatsDto> Handle(GetRecipeStatsQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        // чужий рецепт — 404: його статистика — не для сторонніх
        var recipe = await db.Recipes.AsNoTracking()
            .Where(r => r.Id == request.RecipeId && r.AuthorId == me)
            .Select(r => new { r.Id, r.Slug, r.Title })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Рецепт не знайдено.");

        var period = StatsPeriod.Last(request.Days, KyivTime.DateOf(timeProvider.GetUtcNow()));
        var previousFrom = period.PreviousFrom;
        var rows = await db.RecipeDailyStats.AsNoTracking()
            .Where(s => s.RecipeId == recipe.Id && s.Date >= previousFrom)
            .ToListAsync(cancellationToken);
        var (daily, current, previous) = period.Build(rows.Select(s => new DailyActivityDto(s.Date, s.Views, s.Likes, s.Saves)).ToList());
        return new RecipeStatsDto(recipe.Id, recipe.Slug, recipe.Title, period.Days, current, previous, daily);
    }
}
