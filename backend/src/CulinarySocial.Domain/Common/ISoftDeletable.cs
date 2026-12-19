namespace CulinarySocial.Domain.Common;

/// <summary>
/// М'яке видалення: Remove() у EF перетворюється на заповнення DeletedAt,
/// а глобальний фільтр запитів приховує такі записи.
/// </summary>
public interface ISoftDeletable
{
    DateTimeOffset? DeletedAt { get; }
}
