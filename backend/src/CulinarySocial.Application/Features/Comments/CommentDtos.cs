using CulinarySocial.Application.Features.Recipes.Common;

namespace CulinarySocial.Application.Features.Comments;

/// <param name="Author">null — акаунт видалено («Видалений користувач»)</param>
/// <param name="Text">null — коментар видалено або приховано модерацією</param>
/// <param name="IsByContentAuthor">Позначка «Автор»: коментар автора рецепта (поста, сету)</param>
/// <param name="Replies">Відповіді (лише в кореневих коментарів), старіші першими</param>
public sealed record CommentDto(
    Guid Id,
    Guid? ParentId,
    AuthorSummaryDto? Author,
    string? Text,
    bool IsEdited,
    bool IsDeleted,
    bool IsHidden,
    bool IsByContentAuthor,
    int LikesCount,
    bool IsLikedByMe,
    DateTimeOffset CreatedAt,
    bool IsMine,
    IReadOnlyList<CommentDto> Replies);

/// <summary>Сторінка кореневих коментарів (формат PagedResult) + загальна кількість для заголовка.</summary>
/// <param name="TotalCount">Кореневих гілок — для пагінації</param>
/// <param name="CommentsCount">Усіх невидалених коментарів разом із відповідями</param>
public sealed record CommentsPageDto(IReadOnlyList<CommentDto> Items, int Page, int PageSize, int TotalCount, int CommentsCount);

public sealed record CommentLikeStateDto(bool IsLiked, int LikesCount);
