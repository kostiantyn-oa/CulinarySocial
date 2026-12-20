using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <param name="IsVerified">Верифікований кухар (роль Chef) — бейдж біля імені</param>
public sealed record AuthorSummaryDto(Guid Id, string UserName, string DisplayName, string? AvatarUrl, bool IsVerified);

/// <summary>Картка рецепта: каталог, «Схожі», «Більше від автора», згодом стрічка, головна, колекції.</summary>
public sealed record RecipeCardDto(
    Guid Id,
    string Slug,
    string Title,
    string? Description,
    MediaRefDto? Cover,
    AuthorSummaryDto Author,
    Difficulty Difficulty,
    int? TotalMinutes,
    int Servings,
    decimal RatingAverage,
    int RatingCount,
    int LikesCount,
    bool IsSignature,
    bool IsVegan,
    bool IsVegetarian,
    bool IsGlutenFree,
    bool IsLactoseFree,
    IReadOnlyList<string> AllergenSlugs,
    RecipeStatus Status,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt);
