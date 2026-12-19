namespace CulinarySocial.Domain.Users;

public enum UserStatus
{
    Active,
    /// <summary>Заблоковано модератором (тимчасово до BlockedUntil або постійно).</summary>
    Blocked,
    /// <summary>Користувач видалив акаунт; 30 днів на відновлення (етап 5).</summary>
    Deactivated,
}
