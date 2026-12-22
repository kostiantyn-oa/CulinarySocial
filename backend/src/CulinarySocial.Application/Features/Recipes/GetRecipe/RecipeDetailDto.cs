using CulinarySocial.Application.Features.Dictionaries.GetDictionary;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Application.Features.Recipes.GetRecipe;

public sealed record UnitRefDto(Guid Id, string Name, string Abbreviation);

/// <param name="Id">Id рядка рецепта — за ним фронтенд зіставляє перераховані кількості</param>
/// <param name="Amount">null — «за смаком»</param>
public sealed record RecipeIngredientViewDto(
    Guid Id,
    Guid IngredientId,
    string Name,
    decimal? Amount,
    UnitRefDto? Unit,
    string? Note,
    bool IsOptional,
    bool IsMain,
    IReadOnlyList<string> AllergenSlugs);

public sealed record RecipeIngredientGroupViewDto(Guid Id, string? Title, IReadOnlyList<RecipeIngredientViewDto> Ingredients);

public sealed record RecipeStepViewDto(Guid Id, int Number, string Text, MediaRefDto? Image, int? TimerSeconds);

/// <summary>Сторінка рецепта (/recipes/:slug). Відгуки — окремим запитом /api/recipes/{id}/reviews.</summary>
/// <param name="YouTubeVideoId">Для вбудованого плеєра (youtube-nocookie.com/embed/{id})</param>
/// <param name="IsOwner">Показати «Редагувати»</param>
/// <param name="IsLikedByMe">Стан кнопки лайка (для гостя — false)</param>
/// <param name="IsSavedByMe">Рецепт є хоча б в одній моїй колекції</param>
/// <param name="IsAuthorFollowedByMe">Стан «Підписатися» в картці автора</param>
public sealed record RecipeDetailDto(
    Guid Id,
    string Slug,
    string Title,
    string? Description,
    MediaRefDto? Cover,
    IReadOnlyList<MediaRefDto> Gallery,
    AuthorSummaryDto Author,
    DictionaryItemDto? Cuisine,
    DictionaryItemDto? Category,
    IReadOnlyList<DictionaryItemDto> Tags,
    Difficulty Difficulty,
    int? PrepMinutes,
    int? CookMinutes,
    int? TotalMinutes,
    int Servings,
    string? VideoUrl,
    string? YouTubeVideoId,
    string? TipsHtml,
    string? StoryHtml,
    IReadOnlyList<RecipeIngredientGroupViewDto> IngredientGroups,
    IReadOnlyList<RecipeStepViewDto> Steps,
    bool IsVegan,
    bool IsVegetarian,
    bool IsGlutenFree,
    bool IsLactoseFree,
    IReadOnlyList<string> AllergenSlugs,
    decimal RatingAverage,
    int RatingCount,
    int LikesCount,
    int SavesCount,
    bool IsSignature,
    RecipeStatus Status,
    int Version,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt,
    bool IsOwner,
    bool IsLikedByMe,
    bool IsSavedByMe,
    bool IsAuthorFollowedByMe);
