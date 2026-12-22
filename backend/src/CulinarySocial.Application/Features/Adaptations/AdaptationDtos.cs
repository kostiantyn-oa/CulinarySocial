using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipe;

namespace CulinarySocial.Application.Features.Adaptations;

/// <summary>Оригінал: назва, автор і посилання — авторство завжди видно.</summary>
public sealed record OriginalRecipeDto(Guid Id, string Slug, string Title, MediaRefDto? Cover, AuthorSummaryDto Author, int Servings);

/// <param name="IsOutdated">Автор оновив рецепт після збереження версії — «Оригінальний рецепт змінено»</param>
/// <param name="Recipe">null — оригінал видалено або приховано</param>
public sealed record AdaptationSummaryDto(
    Guid Id, string Title, int Servings, int ReplacementsCount, bool IsOutdated, DateTimeOffset CreatedAt, OriginalRecipeDto? Recipe);

/// <summary>Що було в рецепті до заміни.</summary>
public sealed record ReplacedIngredientDto(string Name, decimal? Amount, UnitRefDto? Unit);

/// <param name="Id">Id рядка рецепта</param>
/// <param name="Amount">Уже перераховано на порції версії</param>
/// <param name="ExactAmount">Для штук: точне значення до округлення</param>
/// <param name="Original">Не null — рядок замінено: підсвітити</param>
/// <param name="Comment">Пояснення до заміни</param>
public sealed record AdaptedIngredientViewDto(
    Guid Id, string Name, decimal? Amount, UnitRefDto? Unit, decimal? ExactAmount, string? Note, bool IsOptional,
    IReadOnlyList<string> AllergenSlugs, ReplacedIngredientDto? Original, string? Comment);

public sealed record AdaptedGroupDto(Guid Id, string? Title, IReadOnlyList<AdaptedIngredientViewDto> Ingredients);

/// <summary>Збережена заміна як є (кількість — на BaseServings порцій): для редагування.</summary>
/// <param name="RecipeIngredientId">null — автор прибрав інгредієнт з оригіналу</param>
public sealed record SavedReplacementDto(
    Guid? RecipeIngredientId, Guid IngredientId, string Name, decimal? Amount, UnitRefDto? Unit, string? Comment);

/// <summary>Мітки, перераховані кодом для інгредієнтів версії (а не оригіналу).</summary>
public sealed record AdaptationLabelsDto(
    bool IsVegan, bool IsVegetarian, bool IsGlutenFree, bool IsLactoseFree, IReadOnlyList<string> AllergenSlugs);

/// <summary>Сторінка версії. Якщо оригінал недоступний, Recipe і Labels — null, а Groups і Steps порожні.</summary>
public sealed record AdaptationDetailDto(
    Guid Id,
    string Title,
    string? Notes,
    int Servings,
    int BaseServings,
    bool IsOutdated,
    DateTimeOffset CreatedAt,
    OriginalRecipeDto? Recipe,
    IReadOnlyList<AdaptedGroupDto> Groups,
    IReadOnlyList<RecipeStepViewDto> Steps,
    AdaptationLabelsDto? Labels,
    IReadOnlyList<SavedReplacementDto> Replacements);
