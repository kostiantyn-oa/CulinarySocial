using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Text;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>
/// Застосовує дані з редактора до рецепта: перевіряє посилання (інгредієнти, одиниці, довідники, власні фото),
/// очищає HTML, нормалізує посилання на відео, перераховує мітки дієт і за потреби — slug.
/// Спільний для створення й оновлення.
/// </summary>
internal sealed class RecipeContentWriter(
    IApplicationDbContext db,
    IHtmlSanitizer htmlSanitizer,
    RecipeSlugGenerator slugGenerator)
{
    public async Task ApplyAsync(Recipe recipe, SaveRecipeRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var rows = request.IngredientGroups.SelectMany(g => g.Ingredients).ToList();
        var ingredientIds = rows.Select(r => r.IngredientId).Distinct().ToList();

        var ingredients = await db.Ingredients
            .Include(i => i.Allergens)
            .Where(i => ingredientIds.Contains(i.Id))
            .ToListAsync(cancellationToken);

        await ValidateReferencesAsync(request, rows, ingredients, userId, cancellationToken);

        recipe.UpdateDetails(new RecipeDetails(
            request.Title,
            request.Description,
            request.CoverId,
            request.CuisineId,
            request.CategoryId,
            request.Difficulty,
            request.PrepMinutes,
            request.CookMinutes,
            request.Servings,
            YouTubeUrl.Normalize(request.VideoUrl)));

        recipe.UpdateTexts(htmlSanitizer.Sanitize(request.TipsHtml), htmlSanitizer.Sanitize(request.StoryHtml));

        recipe.SetIngredientGroups(request.IngredientGroups
            .Select(g => new IngredientGroupInput(g.Id, g.Title, g.Ingredients
                .Select(i => new RecipeIngredientInput(i.Id, i.IngredientId, i.Amount, i.UnitId, i.Note, i.IsOptional, i.IsMain))
                .ToList()))
            .ToList());
        recipe.SetSteps(request.Steps.Select(s => new StepInput(s.Id, s.Text, s.ImageId, s.TimerSeconds)).ToList());
        recipe.SetGallery(request.GalleryIds);
        recipe.SetTags(request.TagIds.ToList());

        var facts = ingredients.ToDictionary(i => i.Id, IngredientFacts.From);
        recipe.ApplyDietLabels(DietLabels.Calculate(ingredientIds.Select(id => facts[id]).ToList()));

        // Поки рецепт не публікувався, адреса йде за назвою; після публікації — заморожена
        if (!recipe.WasEverPublished && !RecipeSlugGenerator.MatchesTitle(recipe.Slug, recipe.Title))
        {
            recipe.ChangeSlug(await slugGenerator.GenerateAsync(recipe.Title, recipe.Id, cancellationToken));
        }
    }

    private async Task ValidateReferencesAsync(
        SaveRecipeRequest request,
        List<RecipeIngredientRequest> rows,
        List<Ingredient> ingredients,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var failures = new List<ValidationFailure>();

        // Інгредієнти: затверджені або власні пропозиції на модерації
        var usable = ingredients
            .Where(i => i.Status == IngredientStatus.Approved
                || (i.Status == IngredientStatus.Pending && i.SuggestedByUserId == userId))
            .Select(i => i.Id)
            .ToHashSet();
        if (rows.Any(r => !usable.Contains(r.IngredientId)))
        {
            failures.Add(new ValidationFailure("Recipe.IngredientGroups",
                "Деякі інгредієнти більше недоступні (відхилені або об'єднані). Оберіть їх заново."));
        }

        var unitIds = rows.Where(r => r.UnitId.HasValue).Select(r => r.UnitId!.Value).Distinct().ToList();
        if (unitIds.Count > 0 && await db.Units.CountAsync(u => unitIds.Contains(u.Id), cancellationToken) != unitIds.Count)
        {
            failures.Add(new ValidationFailure("Recipe.IngredientGroups", "Невідома одиниця виміру."));
        }

        if (request.CuisineId is { } cuisineId && !await db.Cuisines.AnyAsync(c => c.Id == cuisineId, cancellationToken))
        {
            failures.Add(new ValidationFailure("Recipe.CuisineId", "Невідома кухня."));
        }
        if (request.CategoryId is { } categoryId && !await db.Categories.AnyAsync(c => c.Id == categoryId, cancellationToken))
        {
            failures.Add(new ValidationFailure("Recipe.CategoryId", "Невідома категорія."));
        }

        var tagIds = request.TagIds.Distinct().ToList();
        if (tagIds.Count > 0 && await db.Tags.CountAsync(t => tagIds.Contains(t.Id), cancellationToken) != tagIds.Count)
        {
            failures.Add(new ValidationFailure("Recipe.TagIds", "Невідомий тег."));
        }

        // Фото: лише власні завантаження автора — чужий mediaId підставити не вийде
        var mediaIds = request.GalleryIds
            .Concat(request.Steps.Where(s => s.ImageId.HasValue).Select(s => s.ImageId!.Value))
            .Concat(request.CoverId is { } coverId ? new[] { coverId } : Array.Empty<Guid>())
            .Distinct()
            .ToList();
        if (mediaIds.Count > 0
            && await db.MediaFiles.CountAsync(m => mediaIds.Contains(m.Id) && m.OwnerId == userId, cancellationToken) != mediaIds.Count)
        {
            failures.Add(new ValidationFailure("Recipe", "Деякі фото не знайдено. Завантажте їх ще раз."));
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }
}
