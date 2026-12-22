using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Numbers;
using CulinarySocial.Application.Common.Text;
using CulinarySocial.Application.Features.Dictionaries.GetDictionary;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.GetRecipe;

public sealed record GetRecipeQuery(string Slug) : IRequest<RecipeDetailDto>;

internal sealed class GetRecipeQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader)
    : IRequestHandler<GetRecipeQuery, RecipeDetailDto>
{
    public async Task<RecipeDetailDto> Handle(GetRecipeQuery request, CancellationToken cancellationToken)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        var recipe = await db.Recipes.AsNoTracking()
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .Include(r => r.Steps)
            .Include(r => r.Images)
            .Include(r => r.Tags)
            .FirstOrDefaultAsync(r => r.Slug == slug, cancellationToken);

        if (recipe is null
            || !RecipeAccess.CanView(recipe.Status, recipe.AuthorId, currentUser)
            || await db.Users.AnyAsync(u => u.Id == recipe.AuthorId && u.Status == UserStatus.Deactivated, cancellationToken))
        {
            throw new NotFoundException("Рецепт не знайдено.");
        }

        var groups = recipe.IngredientGroups.OrderBy(g => g.Order).ToList();
        var steps = recipe.Steps.OrderBy(s => s.Order).ToList();
        var rows = groups.SelectMany(g => g.Ingredients).ToList();

        var ingredientIds = rows.Select(i => i.IngredientId).Distinct().ToList();
        var ingredients = await db.Ingredients.AsNoTracking()
            .Where(i => ingredientIds.Contains(i.Id))
            .Select(i => new { i.Id, i.Name, Allergens = i.Allergens.OrderBy(a => a.SortOrder).Select(a => a.Slug).ToList() })
            .ToDictionaryAsync(i => i.Id, cancellationToken);

        var units = await db.Units.AsNoTracking()
            .ToDictionaryAsync(u => u.Id, u => new UnitRefDto(u.Id, u.Name, u.Abbreviation), cancellationToken);

        var cuisine = recipe.CuisineId is { } cuisineId
            ? await db.Cuisines.AsNoTracking().Where(c => c.Id == cuisineId)
                .Select(c => new DictionaryItemDto(c.Id, c.Name, c.Slug)).FirstOrDefaultAsync(cancellationToken)
            : null;
        var category = recipe.CategoryId is { } categoryId
            ? await db.Categories.AsNoTracking().Where(c => c.Id == categoryId)
                .Select(c => new DictionaryItemDto(c.Id, c.Name, c.Slug)).FirstOrDefaultAsync(cancellationToken)
            : null;

        var tagIds = recipe.Tags.Select(t => t.TagId).ToList();
        var tags = await db.Tags.AsNoTracking()
            .Where(t => tagIds.Contains(t.Id))
            .OrderBy(t => t.SortOrder)
            .Select(t => new DictionaryItemDto(t.Id, t.Name, t.Slug))
            .ToListAsync(cancellationToken);

        var mediaIds = recipe.Images.Select(i => i.MediaId)
            .Concat(steps.Where(s => s.ImageId.HasValue).Select(s => s.ImageId!.Value))
            .Concat(recipe.CoverId is { } coverId ? new[] { coverId } : Array.Empty<Guid>())
            .Distinct()
            .ToList();
        var media = await loader.LoadMediaAsync(mediaIds, cancellationToken);
        var authors = await loader.LoadAuthorsAsync([recipe.AuthorId], cancellationToken);
        var me = currentUser.UserId;
        var isLiked = me is not null
            && await db.RecipeLikes.AnyAsync(l => l.UserId == me && l.RecipeId == recipe.Id, cancellationToken);
        var isSaved = me is not null
            && await db.CollectionRecipes.AnyAsync(
                x => x.RecipeId == recipe.Id && db.Collections.Any(c => c.Id == x.CollectionId && c.UserId == me), cancellationToken);
        var isFollowing = me is not null
            && await db.Follows.AnyAsync(f => f.FollowerId == me && f.FolloweeId == recipe.AuthorId, cancellationToken);

        return new RecipeDetailDto(
            recipe.Id,
            recipe.Slug,
            recipe.Title,
            recipe.Description,
            recipe.CoverId is { } cover ? media.GetValueOrDefault(cover) : null,
            recipe.Images.OrderBy(i => i.Order).Select(i => media.GetValueOrDefault(i.MediaId)).OfType<MediaRefDto>().ToList(),
            authors[recipe.AuthorId],
            cuisine,
            category,
            tags,
            recipe.Difficulty,
            recipe.PrepMinutes,
            recipe.CookMinutes,
            recipe.TotalMinutes,
            recipe.Servings,
            recipe.VideoUrl,
            YouTubeUrl.TryGetVideoId(recipe.VideoUrl, out var videoId) ? videoId : null,
            recipe.TipsHtml,
            recipe.StoryHtml,
            groups.Select(g => new RecipeIngredientGroupViewDto(
                g.Id,
                g.Title,
                g.Ingredients.OrderBy(i => i.Order)
                    .Where(i => ingredients.ContainsKey(i.IngredientId))
                    .Select(i => new RecipeIngredientViewDto(
                        i.Id,
                        i.IngredientId,
                        ingredients[i.IngredientId].Name,
                        i.Amount.Trim(),
                        i.UnitId is { } unitId ? units.GetValueOrDefault(unitId) : null,
                        i.Note,
                        i.IsOptional,
                        i.IsMain,
                        ingredients[i.IngredientId].Allergens))
                    .ToList()))
                .ToList(),
            steps.Select((s, index) => new RecipeStepViewDto(
                s.Id, index + 1, s.Text, s.ImageId is { } imageId ? media.GetValueOrDefault(imageId) : null, s.TimerSeconds)).ToList(),
            recipe.IsVegan,
            recipe.IsVegetarian,
            recipe.IsGlutenFree,
            recipe.IsLactoseFree,
            recipe.AllergenSlugs,
            recipe.RatingAverage,
            recipe.RatingCount,
            recipe.LikesCount,
            recipe.SavesCount,
            recipe.IsSignature,
            recipe.Status,
            recipe.Version,
            recipe.PublishedAt,
            recipe.UpdatedAt,
            currentUser.UserId == recipe.AuthorId,
            isLiked,
            isSaved,
            isFollowing);
    }
}
