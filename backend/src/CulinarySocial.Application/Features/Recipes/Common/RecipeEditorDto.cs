using CulinarySocial.Application.Features.Dictionaries;
using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Application.Features.Recipes.Common;

public sealed record MediaRefDto(Guid Id, string Url, int Width, int Height);

/// <summary>
/// Рецепт для редактора: усі id рядків (їх редактор надсилає назад при наступному збереженні),
/// дані для попереднього перегляду (фото, назви інгредієнтів) і причини, що заважають публікації.
/// </summary>
/// <param name="SignatureCount">Скільки фірмових рецептів у автора (ліміт — 5)</param>
public sealed record RecipeEditorDto(
    Guid Id,
    string Slug,
    RecipeStatus Status,
    int Version,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt,
    string Title,
    string? Description,
    MediaRefDto? Cover,
    Guid? CuisineId,
    Guid? CategoryId,
    Difficulty Difficulty,
    int? PrepMinutes,
    int? CookMinutes,
    int Servings,
    string? VideoUrl,
    string? TipsHtml,
    string? StoryHtml,
    IReadOnlyList<MediaRefDto> Gallery,
    IReadOnlyList<Guid> TagIds,
    IReadOnlyList<EditorIngredientGroupDto> IngredientGroups,
    IReadOnlyList<EditorStepDto> Steps,
    bool IsVegan,
    bool IsVegetarian,
    bool IsGlutenFree,
    bool IsLactoseFree,
    IReadOnlyList<string> AllergenSlugs,
    IReadOnlyList<string> PublishProblems,
    bool IsSignature,
    int SignatureCount);

public sealed record EditorIngredientGroupDto(Guid Id, string? Title, IReadOnlyList<EditorIngredientDto> Ingredients);

public sealed record EditorIngredientDto(
    Guid Id, IngredientDto Ingredient, decimal? Amount, Guid? UnitId, string? Note, bool IsOptional, bool IsMain);

public sealed record EditorStepDto(Guid Id, string Text, MediaRefDto? Image, int? TimerSeconds);
