using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Common;

namespace CulinarySocial.Application.Features.Blog.Common;

public sealed record BlogPostCardDto(
    Guid Id,
    string Slug,
    string Title,
    string? Excerpt,
    MediaRefDto? Cover,
    AuthorSummaryDto Author,
    IReadOnlyList<TagRefDto> Tags,
    int ReadingMinutes,
    int LikesCount,
    ContentStatus Status,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt);

/// <param name="ContentHtml">Очищений HTML із мітками data-embed</param>
/// <param name="Images">Фото, на які посилаються мітки image</param>
/// <param name="Recipes">Рецепти для міток recipe — лише ті, що досі опубліковані</param>
public sealed record BlogPostDto(
    Guid Id,
    string Slug,
    string Title,
    MediaRefDto? Cover,
    AuthorSummaryDto Author,
    IReadOnlyList<TagRefDto> Tags,
    string? ContentHtml,
    IReadOnlyList<MediaRefDto> Images,
    IReadOnlyList<RecipeCardDto> Recipes,
    int ReadingMinutes,
    int LikesCount,
    ContentStatus Status,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt,
    bool IsOwner,
    bool IsLikedByMe,
    bool IsAuthorFollowedByMe);

/// <summary>Пост для редактора.</summary>
/// <param name="PublishProblems">Що заважає публікації (порожньо — можна)</param>
public sealed record BlogPostEditorDto(
    Guid Id,
    string Slug,
    ContentStatus Status,
    string Title,
    MediaRefDto? Cover,
    string? ContentHtml,
    IReadOnlyList<MediaRefDto> Images,
    IReadOnlyList<RecipeCardDto> Recipes,
    IReadOnlyList<Guid> TagIds,
    int ReadingMinutes,
    DateTimeOffset? PublishedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<string> PublishProblems);
