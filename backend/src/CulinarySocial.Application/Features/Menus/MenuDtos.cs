using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipe;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Menus;

namespace CulinarySocial.Application.Features.Menus;

/// <param name="Cover">Власна обкладинка або фото першого рецепта, де воно є</param>
/// <param name="RecipesCount">Скільки страв видно відвідувачам</param>
public sealed record MenuSetCardDto(
    Guid Id,
    string Slug,
    string Title,
    string? Description,
    MediaRefDto? Cover,
    AuthorSummaryDto Author,
    IReadOnlyList<TagRefDto> Tags,
    MenuLayout Layout,
    int SectionsCount,
    int RecipesCount,
    CookingTime Time,
    int LikesCount,
    int SavesCount,
    ContentStatus Status,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt);

/// <param name="Title">null — без назви (день: «День 1» дописує сайт)</param>
public sealed record MenuSectionDto(Guid Id, string? Title, CookingTime Time, IReadOnlyList<RecipeCardDto> Recipes);

/// <param name="UnavailableCount">Скільки страв сету вже недоступні: рецепт видалено або приховано</param>
public sealed record MenuSetDto(
    Guid Id,
    string Slug,
    string Title,
    string? Description,
    MediaRefDto? Cover,
    AuthorSummaryDto Author,
    IReadOnlyList<TagRefDto> Tags,
    MenuLayout Layout,
    IReadOnlyList<MenuSectionDto> Sections,
    CookingTime Time,
    int UnavailableCount,
    int LikesCount,
    int SavesCount,
    ContentStatus Status,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt,
    bool IsOwner,
    bool IsLikedByMe,
    bool IsSavedByMe,
    bool IsAuthorFollowedByMe);

/// <summary>Рецепт у конструкторі; IsAvailable = false — видалений або прихований, читачі його не бачать.</summary>
public sealed record MenuEditorItemDto(Guid RecipeId, RecipeCardDto? Recipe, bool IsAvailable);

public sealed record MenuEditorSectionDto(string? Title, IReadOnlyList<MenuEditorItemDto> Items);

/// <param name="PublishProblems">Що заважає публікації (порожньо — можна)</param>
public sealed record MenuSetEditorDto(
    Guid Id,
    string Slug,
    ContentStatus Status,
    string Title,
    string? Description,
    MediaRefDto? Cover,
    MenuLayout Layout,
    IReadOnlyList<MenuEditorSectionDto> Sections,
    IReadOnlyList<Guid> TagIds,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<string> PublishProblems);

public sealed record MenuIngredientDto(string Name, string? Note, bool IsOptional, decimal? Amount, UnitRefDto? Unit, decimal? ExactAmount);

public sealed record MenuRecipeScaleDto(Guid RecipeId, int BaseServings, IReadOnlyList<MenuIngredientDto> Ingredients);

/// <summary>Кожна страва — по одній порції на гостя.</summary>
public sealed record MenuScaleDto(int Guests, IReadOnlyList<MenuRecipeScaleDto> Recipes);

/// <summary>Мої сети в Студії.</summary>
public sealed record StudioMenusDto(CulinarySocial.Application.Common.Models.PagedResult<MenuSetCardDto> Menus, StudioContentCountsDto Counts);
