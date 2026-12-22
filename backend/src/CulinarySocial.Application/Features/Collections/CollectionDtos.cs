using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;

namespace CulinarySocial.Application.Features.Collections;

/// <param name="Cover">Власна обкладинка або фото першого рецепта</param>
/// <param name="RecipesCount">Лише рецепти, які зараз видно (без прихованих і видалених)</param>
/// <param name="ContainsRecipe">Чи є в колекції рецепт із параметра recipeId (меню «Зберегти»)</param>
public sealed record CollectionSummaryDto(
    Guid Id,
    string Name,
    string? Description,
    MediaRefDto? Cover,
    bool IsPublic,
    bool IsDefault,
    int RecipesCount,
    bool ContainsRecipe);

/// <param name="CustomCover">Лише власна обкладинка — для форми редагування</param>
public sealed record CollectionDetailDto(
    Guid Id,
    string Name,
    string? Description,
    MediaRefDto? Cover,
    MediaRefDto? CustomCover,
    bool IsPublic,
    bool IsDefault,
    AuthorSummaryDto Owner,
    bool IsMine,
    PagedResult<RecipeCardDto> Recipes);

/// <param name="IsSaved">Рецепт є хоча б в одній моїй колекції</param>
public sealed record SaveStateDto(bool IsSaved, int SavesCount);
