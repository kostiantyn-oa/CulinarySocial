namespace CulinarySocial.Domain.Users;

/// <summary>Роль користувача. Ключ — пара (UserId, Role); у одного користувача може бути кілька ролей.</summary>
public sealed class UserRole
{
    private UserRole() { } // для EF Core

    internal UserRole(Guid userId, Role role)
    {
        UserId = userId;
        Role = role;
    }

    public Guid UserId { get; private set; }
    public Role Role { get; private set; }
}
