using CulinarySocial.Application.Features.Recipes.Common;

namespace CulinarySocial.Application.Features.Reviews;

/// <param name="Author">null — акаунт видалено: показуємо «Видалений користувач» без посилання</param>
/// <param name="AdaptationTitle">Готували «Мою версію» — позначка «Адаптовано: без горіхів». Сама версія приватна</param>
/// <param name="AdaptationId">Лише для власника відгуку — для форми редагування</param>
public sealed record ReviewDto(
    Guid Id,
    Guid RecipeId,
    AuthorSummaryDto? Author,
    int Rating,
    string Text,
    IReadOnlyList<MediaRefDto> Photos,
    bool IsAuthorsChoice,
    string? AdaptationTitle,
    Guid? AdaptationId,
    string? AuthorReply,
    DateTimeOffset? AuthorReplyAt,
    DateTimeOffset CreatedAt,
    bool IsMine);

public sealed record RatingBucketDto(int Rating, int Count);

/// <param name="Distribution">Розподіл оцінок від 5 до 1 зірки (усі п'ять рядків, навіть нульові)</param>
public sealed record ReviewSummaryDto(decimal Average, int Count, IReadOnlyList<RatingBucketDto> Distribution, int PhotosCount);

/// <summary>Блок відгуків на сторінці рецепта.</summary>
/// <param name="MyReview">Власний відгук — для форми редагування</param>
/// <param name="CanReview">Можна написати відгук: увійшов, не автор рецепта, ще не писав (email перевіряє фронтенд/сервер)</param>
/// <param name="IsRecipeAuthor">Показати «Відповісти» й «Вибір автора»</param>
public sealed record RecipeReviewsDto(
    ReviewSummaryDto Summary,
    ReviewDto? MyReview,
    bool CanReview,
    bool IsRecipeAuthor,
    Common.Models.PagedResult<ReviewDto> Reviews);

/// <summary>Фото галереї «Як це вийшло в інших».</summary>
public sealed record ReviewPhotoDto(Guid ReviewId, MediaRefDto Photo, int Rating, AuthorSummaryDto? Author, DateTimeOffset CreatedAt);

public sealed record RecipeRefDto(Guid Id, string Slug, string Title, MediaRefDto? Cover);

/// <summary>Вкладка «Відгуки» в профілі: відгук + рецепт, до якого він написаний.</summary>
public sealed record UserReviewDto(ReviewDto Review, RecipeRefDto Recipe);
