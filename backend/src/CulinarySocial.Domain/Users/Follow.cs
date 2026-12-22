using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Users;

/// <summary>Підписка: публічна, без підтвердження (специфікація). Ключ — пара (FollowerId, FolloweeId).</summary>
public sealed class Follow
{
    private Follow() { } // для EF Core

    private Follow(Guid followerId, Guid followeeId, DateTimeOffset createdAt)
    {
        FollowerId = followerId;
        FolloweeId = followeeId;
        CreatedAt = createdAt;
    }

    public Guid FollowerId { get; private set; }
    public Guid FolloweeId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static Follow Create(Guid followerId, Guid followeeId, DateTimeOffset now)
    {
        if (followerId == followeeId)
        {
            throw new DomainException("Не можна підписатися на себе.");
        }

        return new Follow(followerId, followeeId, now);
    }
}
