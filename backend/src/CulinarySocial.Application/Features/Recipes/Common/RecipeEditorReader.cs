using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Dictionaries;
using CulinarySocial.Domain.Recipes;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>Завантаження рецепта для редагування (з перевіркою власника) і побудова RecipeEditorDto.</summary>
internal sealed class RecipeEditorReader(IApplicationDbContext db, IFileStorage fileStorage)
{
    /// <summary>Рецепт з усіма дочірніми рядками, відстежуваний EF (для змін).</summary>
    public async Task<Recipe> LoadOwnedAsync(Guid recipeId, Guid userId, CancellationToken cancellationToken)
    {
        var recipe = await db.Recipes
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .Include(r => r.Steps)
            .Include(r => r.Images)
            .Include(r => r.Tags)
            .FirstOrDefaultAsync(r => r.Id == recipeId, cancellationToken)
            ?? throw new NotFoundException("Рецепт", recipeId);

        if (!recipe.IsOwnedBy(userId))
        {
            throw new ForbiddenAccessException("Редагувати рецепт може лише його автор.");
        }

        return recipe;
    }

    public async Task<RecipeEditorDto> ToDtoAsync(Recipe recipe, Guid userId, CancellationToken cancellationToken)
    {
        var groups = recipe.IngredientGroups.OrderBy(g => g.Order).ToList();
        var steps = recipe.Steps.OrderBy(s => s.Order).ToList();

        var ingredientIds = groups.SelectMany(g => g.Ingredients).Select(i => i.IngredientId).Distinct().ToList();
        var ingredients = await db.Ingredients.AsNoTracking()
            .Where(i => ingredientIds.Contains(i.Id))
            .Select(i => new IngredientDto(
                i.Id, i.Name, i.CategoryId, i.IsVegan, i.IsVegetarian, i.IsBasic, i.Status,
                i.Allergens.OrderBy(a => a.SortOrder).Select(a => a.Slug).ToList(), null))
            .ToDictionaryAsync(i => i.Id, cancellationToken);

        var mediaIds = recipe.Images.Select(i => i.MediaId)
            .Concat(steps.Where(s => s.ImageId.HasValue).Select(s => s.ImageId!.Value))
            .Concat(recipe.CoverId is { } coverId ? new[] { coverId } : Array.Empty<Guid>())
            .Distinct()
            .ToList();
        var media = (await db.MediaFiles.AsNoTracking()
                .Where(m => mediaIds.Contains(m.Id))
                .Select(m => new { m.Id, m.Path, m.Width, m.Height })
                .ToListAsync(cancellationToken))
            .ToDictionary(m => m.Id, m => new MediaRefDto(m.Id, fileStorage.GetPublicUrl(m.Path), m.Width, m.Height));

        var emailConfirmed = await db.Users.Where(u => u.Id == userId).Select(u => u.EmailConfirmed).FirstOrDefaultAsync(cancellationToken);
        var problems = recipe.GetPublishProblems().ToList();
        if (!emailConfirmed)
        {
            problems.Insert(0, "Підтвердьте email, щоб публікувати рецепти.");
        }

        return new RecipeEditorDto(
            recipe.Id,
            recipe.Slug,
            recipe.Status,
            recipe.Version,
            recipe.PublishedAt,
            recipe.UpdatedAt,
            recipe.Title,
            recipe.Description,
            recipe.CoverId is { } cover ? media.GetValueOrDefault(cover) : null,
            recipe.CuisineId,
            recipe.CategoryId,
            recipe.Difficulty,
            recipe.PrepMinutes,
            recipe.CookMinutes,
            recipe.Servings,
            recipe.VideoUrl,
            recipe.TipsHtml,
            recipe.StoryHtml,
            recipe.Images.OrderBy(i => i.Order).Select(i => media.GetValueOrDefault(i.MediaId)).OfType<MediaRefDto>().ToList(),
            recipe.Tags.Select(t => t.TagId).ToList(),
            groups.Select(g => new EditorIngredientGroupDto(
                g.Id,
                g.Title,
                g.Ingredients.OrderBy(i => i.Order)
                    .Where(i => ingredients.ContainsKey(i.IngredientId))
                    .Select(i => new EditorIngredientDto(
                        i.Id, ingredients[i.IngredientId], i.Amount, i.UnitId, i.Note, i.IsOptional, i.IsMain))
                    .ToList()))
                .ToList(),
            steps.Select(s => new EditorStepDto(
                s.Id, s.Text, s.ImageId is { } imageId ? media.GetValueOrDefault(imageId) : null, s.TimerSeconds)).ToList(),
            recipe.IsVegan,
            recipe.IsVegetarian,
            recipe.IsGlutenFree,
            recipe.IsLactoseFree,
            recipe.AllergenSlugs,
            problems,
            recipe.IsSignature,
            await db.Recipes.CountAsync(r => r.AuthorId == recipe.AuthorId && r.IsSignature, cancellationToken));
    }
}
