using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Users;

/// <summary>
/// Користувач. Власна модель без ASP.NET Identity: стан змінюється лише через методи,
/// тому правила (нормалізація email, обов'язкова роль User тощо) не обійти ззовні.
/// </summary>
public sealed class User : AuditableEntity
{
    private readonly List<UserRole> _roles = [];
    private readonly List<UserSocialLink> _socialLinks = [];
    private readonly List<UserAllergen> _allergens = [];
    private readonly List<UserDiet> _diets = [];
    private readonly List<UserDislikedIngredient> _dislikedIngredients = [];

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
    /// <summary>null для заблокованого — безстроково</summary>
    public DateTimeOffset? BlockedUntil { get; private set; }
    /// <summary>Причину бачить користувач, коли намагається увійти</summary>
    public string? BlockReason { get; private set; }
    /// <summary>Коли користувач видалив акаунт (відлік 30 днів на відновлення)</summary>
    public DateTimeOffset? DeactivatedAt { get; private set; }
    /// <summary>Коли персональні дані остаточно знеособлено (після 30 днів)</summary>
    public DateTimeOffset? AnonymizedAt { get; private set; }

    public IReadOnlyCollection<UserRole> Roles => _roles.AsReadOnly();
    public IReadOnlyCollection<UserSocialLink> SocialLinks => _socialLinks.AsReadOnly();
    public IReadOnlyCollection<UserAllergen> Allergens => _allergens.AsReadOnly();
    public IReadOnlyCollection<UserDiet> Diets => _diets.AsReadOnly();
    public IReadOnlyCollection<UserDislikedIngredient> DislikedIngredients => _dislikedIngredients.AsReadOnly();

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

    /// <summary>
    /// Прив'язка Google (злиття за підтвердженим email або з налаштувань).
    /// confirmsEmail = false, якщо пошта в Google інша, ніж в акаунті: тоді наш email лишається непідтвердженим.
    /// </summary>
    public void LinkGoogle(string googleId, bool confirmsEmail = true)
    {
        if (string.IsNullOrWhiteSpace(googleId))
        {
            throw new DomainException("Ідентифікатор Google не може бути порожнім.");
        }

        GoogleId = googleId;
        if (confirmsEmail)
        {
            EmailConfirmed = true;
        }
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

    /// <summary>Повний перелік ролей з адмінки; базова User лишається завжди.</summary>
    /// <returns>Що саме змінилося — для журналу</returns>
    public (IReadOnlyList<Role> Added, IReadOnlyList<Role> Removed) SetRoles(IEnumerable<Role> roles)
    {
        if (IsDeactivated)
        {
            throw new DomainException("Цей акаунт видалено: ролі змінити не можна.");
        }

        var wanted = roles.Append(Role.User).ToHashSet();
        var added = wanted.Where(r => !HasRole(r)).Order().ToList();
        var removed = _roles.Select(r => r.Role).Where(r => !wanted.Contains(r)).Order().ToList();
        added.ForEach(AddRole);
        removed.ForEach(RemoveRole);
        return (added, removed);
    }

    public bool IsBlocked(DateTimeOffset now)
        => Status == UserStatus.Blocked && (BlockedUntil is null || BlockedUntil > now);

    /// <param name="until">null — безстроково</param>
    public void Block(DateTimeOffset? until, string reason)
    {
        if (IsDeactivated)
        {
            throw new DomainException("Цей акаунт уже видалено.");
        }

        Status = UserStatus.Blocked;
        BlockedUntil = until;
        BlockReason = reason;
    }

    public void Unblock()
    {
        if (Status == UserStatus.Blocked)
        {
            Status = UserStatus.Active;
            BlockedUntil = null;
            BlockReason = null;
        }
    }

    // ---------- Профіль ----------

    public void UpdateProfile(string displayName, string? bio, string? city)
    {
        var name = displayName.Trim();
        if (name.Length == 0 || name.Length > UserConstraints.DisplayNameMaxLength)
        {
            throw new DomainException($"Ім'я — від 1 до {UserConstraints.DisplayNameMaxLength} символів.");
        }

        DisplayName = name;
        Bio = Limit(bio, UserConstraints.BioMaxLength, "Біографія");
        City = Limit(city, UserConstraints.CityMaxLength, "Місто");
    }

    public void SetAvatar(Guid? mediaId) => AvatarId = mediaId;

    /// <summary>Посилання на соцмережі: по одному на тип, лише абсолютні http(s)-адреси.</summary>
    public void SetSocialLinks(IReadOnlyCollection<(SocialLinkType Type, string Url)> links)
    {
        var normalized = new Dictionary<SocialLinkType, string>();
        foreach (var (type, rawUrl) in links)
        {
            var url = rawUrl.Trim();
            if (url.Length == 0)
            {
                continue;
            }
            if (url.Length > UserConstraints.SocialLinkUrlMaxLength
                || !Uri.TryCreate(url, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            {
                throw new DomainException($"Некоректне посилання: {url}");
            }
            if (!normalized.TryAdd(type, url))
            {
                throw new DomainException($"Посилання {type} вказано двічі.");
            }
        }

        _socialLinks.RemoveAll(l => !normalized.ContainsKey(l.Type));
        foreach (var (type, url) in normalized)
        {
            var existing = _socialLinks.Find(l => l.Type == type);
            if (existing is null)
            {
                _socialLinks.Add(new UserSocialLink(Id, type, url));
            }
            else
            {
                existing.SetUrl(url);
            }
        }
    }

    /// <summary>Харчовий профіль цілком: наявні рядки, що лишилися, не перестворюються.</summary>
    public void SetDietProfile(IEnumerable<Guid> allergenIds, IEnumerable<Diet> diets, IEnumerable<Guid> dislikedIngredientIds)
    {
        var allergens = allergenIds.ToHashSet();
        var dietSet = diets.ToHashSet();
        var disliked = dislikedIngredientIds.ToHashSet();
        if (disliked.Count > UserConstraints.MaxDislikedIngredients)
        {
            throw new DomainException($"Нелюбимих інгредієнтів — не більше {UserConstraints.MaxDislikedIngredients}.");
        }

        Sync(_allergens, allergens, a => a.AllergenId, id => new UserAllergen(Id, id));
        Sync(_diets, dietSet, d => d.Diet, d => new UserDiet(Id, d));
        Sync(_dislikedIngredients, disliked, i => i.IngredientId, id => new UserDislikedIngredient(Id, id));
    }

    /// <summary>Пропозицію інгредієнта об'єднано з наявним.</summary>
    public void ReplaceDislikedIngredient(Guid fromId, Guid toId)
    {
        if (_dislikedIngredients.RemoveAll(i => i.IngredientId == fromId) > 0 && !_dislikedIngredients.Exists(i => i.IngredientId == toId))
        {
            _dislikedIngredients.Add(new UserDislikedIngredient(Id, toId));
        }
    }

    /// <summary>Новий email треба підтвердити знову (публікація знову недоступна до підтвердження).</summary>
    public void ChangeEmail(string email)
    {
        var normalized = NormalizeEmail(email);
        if (normalized == Email)
        {
            return;
        }

        Email = normalized;
        EmailConfirmed = false;
    }

    // ---------- Видалення акаунта ----------

    public bool IsDeactivated => Status == UserStatus.Deactivated;

    public bool CanBeRestored(DateTimeOffset now)
        => IsDeactivated && AnonymizedAt is null && DeactivatedAt is { } at && now < at.AddDays(UserConstraints.RestoreDays);

    /// <summary>Профіль і рецепти зникають із сайту; 30 днів акаунт можна відновити входом.</summary>
    public void Deactivate(DateTimeOffset now)
    {
        if (IsBlocked(now))
        {
            throw new DomainException("Заблокований акаунт не можна видалити до завершення блокування.");
        }
        if (IsDeactivated)
        {
            return;
        }

        Status = UserStatus.Deactivated;
        DeactivatedAt = now;
    }

    public void Restore(DateTimeOffset now)
    {
        if (!CanBeRestored(now))
        {
            throw new DomainException("Цей акаунт більше не можна відновити.");
        }

        Status = UserStatus.Active;
        DeactivatedAt = null;
    }

    /// <summary>
    /// Після 30 днів: персональні дані стираються, а відгуки й коментарі лишаються
    /// з підписом «Видалений користувач». Email і @username звільняються для нових реєстрацій.
    /// </summary>
    public void Anonymize(DateTimeOffset now)
    {
        if (!IsDeactivated || AnonymizedAt is not null)
        {
            return;
        }

        var stamp = Id.ToString("N")[^16..];
        Email = $"deleted-{stamp}@deleted.invalid";
        UserName = $"deleted_{stamp}";
        DisplayName = DeletedDisplayName;
        PasswordHash = null;
        GoogleId = null;
        AvatarId = null;
        Bio = null;
        City = null;
        _socialLinks.Clear();
        _allergens.Clear();
        _diets.Clear();
        _dislikedIngredients.Clear();
        AnonymizedAt = now;
    }

    public const string DeletedDisplayName = "Видалений користувач";

    private static string? Limit(string? value, int maxLength, string field)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{field} — не більше {maxLength} символів.");
        }
        return trimmed;
    }

    private static void Sync<TItem, TKey>(List<TItem> items, HashSet<TKey> wanted, Func<TItem, TKey> key, Func<TKey, TItem> create)
    {
        items.RemoveAll(i => !wanted.Contains(key(i)));
        foreach (var value in wanted.Where(v => !items.Exists(i => EqualityComparer<TKey>.Default.Equals(key(i), v))))
        {
            items.Add(create(value));
        }
    }
}
