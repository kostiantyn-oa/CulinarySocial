using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Users;

/// <summary>
/// Користувач. Власна модель без ASP.NET Identity: стан змінюється лише через методи,
/// тому правила (нормалізація email, обов'язкова роль User тощо) не обійти ззовні.
/// </summary>
public sealed class User : AuditableEntity
{
    private readonly List<UserRole> _roles = [];

    private User() { } // для EF Core

    private User(string email, string userName, string displayName)
    {
        Email = NormalizeEmail(email);
        UserName = NormalizeUserName(userName);
        DisplayName = displayName.Trim();
        _roles.Add(new UserRole(Id, Role.User));
    }

    public string Email { get; private set; } = null!;
    public string UserName { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    /// <summary>null — акаунт створено через Google і пароль ще не задано.</summary>
    public string? PasswordHash { get; private set; }
    public string? GoogleId { get; private set; }
    public bool EmailConfirmed { get; private set; }
    public Guid? AvatarId { get; private set; }
    public string? Bio { get; private set; }
    public string? City { get; private set; }
    public UserStatus Status { get; private set; } = UserStatus.Active;
    public DateTimeOffset? BlockedUntil { get; private set; }

    public IReadOnlyCollection<UserRole> Roles => _roles.AsReadOnly();

    public bool HasPassword => PasswordHash is not null;

    public static User CreateWithPassword(string email, string userName, string displayName, string passwordHash)
    {
        var user = new User(email, userName, displayName);
        user.SetPasswordHash(passwordHash);
        return user;
    }

    /// <summary>Google вже підтвердив email, тому акаунт одразу підтверджений.</summary>
    public static User CreateFromGoogle(string email, string userName, string displayName, string googleId)
    {
        var user = new User(email, userName, displayName);
        user.LinkGoogle(googleId);
        return user;
    }

    /// <summary>Email без пробілів і в нижньому регістрі — для збереження та пошуку.</summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static string NormalizeUserName(string userName) => userName.Trim().TrimStart('@').ToLowerInvariant();

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Хеш пароля не може бути порожнім.");
        }

        PasswordHash = passwordHash;
    }

    public void ConfirmEmail() => EmailConfirmed = true;

    /// <summary>Прив'язка Google (зокрема злиття з наявним акаунтом за підтвердженим email).</summary>
    public void LinkGoogle(string googleId)
    {
        if (string.IsNullOrWhiteSpace(googleId))
        {
            throw new DomainException("Ідентифікатор Google не може бути порожнім.");
        }

        GoogleId = googleId;
        EmailConfirmed = true;
    }

    public void UnlinkGoogle()
    {
        if (!HasPassword)
        {
            throw new DomainException("Спершу задайте пароль, інакше не буде способу увійти.");
        }

        GoogleId = null;
    }

    public void ChangeUserName(string userName) => UserName = NormalizeUserName(userName);

    public bool HasRole(Role role) => _roles.Exists(r => r.Role == role);

    public void AddRole(Role role)
    {
        if (!HasRole(role))
        {
            _roles.Add(new UserRole(Id, role));
        }
    }

    public void RemoveRole(Role role)
    {
        if (role == Role.User)
        {
            throw new DomainException("Базову роль User забрати не можна.");
        }

        _roles.RemoveAll(r => r.Role == role);
    }

    public bool IsBlocked(DateTimeOffset now)
        => Status == UserStatus.Blocked && (BlockedUntil is null || BlockedUntil > now);
}
