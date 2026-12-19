namespace CulinarySocial.Domain.Users;

/// <summary>Ролі (гість — це відсутність автентифікації, тому окремої ролі немає).</summary>
public enum Role
{
    User,
    Chef,
    Moderator,
    Admin,
}
