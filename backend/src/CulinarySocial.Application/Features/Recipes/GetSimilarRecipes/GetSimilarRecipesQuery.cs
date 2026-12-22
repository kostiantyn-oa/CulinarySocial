using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.GetSimilarRecipes;

/// <summary>
/// «Схожі рецепти»: бали за спільну категорію (3), кухню (2), кожен спільний тег (1)
/// і кожен спільний основний інгредієнт (2). Рахується одним SQL-запитом; рівні бали — за рейтингом і новизною.
/// </summary>
public sealed record GetSimilarRecipesQuery(Guid Id, int Limit = GetSimilarRecipesQuery.DefaultLimit)
    : IRequest<IReadOnlyList<RecipeCardDto>>
{
    public const int DefaultLimit = 6;
    public const int MaxLimit = 12;
}

public sealed class GetSimilarRecipesQueryValidator : AbstractValidator<GetSimilarRecipesQuery>
{
    public GetSimilarRecipesQueryValidator() => RuleFor(x => x.Limit).InclusiveBetween(1, GetSimilarRecipesQuery.MaxLimit);
}

internal sealed class GetSimilarRecipesQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader)
    : IRequestHandler<GetSimilarRecipesQuery, IReadOnlyList<RecipeCardDto>>
{
    public async Task<IReadOnlyList<RecipeCardDto>> Handle(GetSimilarRecipesQuery request, CancellationToken cancellationToken)
    {
        var source = await db.Recipes.AsNoTracking()
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .Include(r => r.Tags)
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

        if (source is null || !RecipeAccess.CanView(source.Status, source.AuthorId, currentUser))
        {
            throw new NotFoundException("Рецепт не знайдено.");
        }

        var sourceId = source.Id;
        var categoryId = source.CategoryId;
        var cuisineId = source.CuisineId;
        var tagIds = source.Tags.Select(t => t.TagId).ToList();
        var mainIds = source.AllIngredients.Where(i => i.IsMain).Select(i => i.IngredientId).Distinct().ToList();

        var ids = await db.Recipes.AsNoTracking()
            .Where(r => r.Status == RecipeStatus.Published && r.Id != sourceId)
            .Where(r => !db.Users.Any(u => u.Id == r.AuthorId && u.Status == UserStatus.Deactivated))
            .Select(r => new
            {
                r.Id,
                r.RatingAverage,
                r.PublishedAt,
                Score = (categoryId != null && r.CategoryId == categoryId ? 3 : 0)
                    + (cuisineId != null && r.CuisineId == cuisineId ? 2 : 0)
                    + r.Tags.Count(t => tagIds.Contains(t.TagId))
                    + 2 * r.IngredientGroups.SelectMany(g => g.Ingredients).Count(i => i.IsMain && mainIds.Contains(i.IngredientId)),
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.RatingAverage)
            .ThenByDescending(x => x.PublishedAt)
            .Take(request.Limit)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        return await loader.LoadAsync(ids, cancellationToken);
    }
}
