namespace CulinarySocial.Domain.Comments;

/// <summary>Лайк коментаря. Ключ — (UserId, CommentId).</summary>
public sealed class CommentLike
{
    private CommentLike() { } // для EF Core

    public CommentLike(Guid userId, Guid commentId, DateTimeOffset createdAt)
    {
        UserId = userId;
        CommentId = commentId;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public Guid CommentId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
