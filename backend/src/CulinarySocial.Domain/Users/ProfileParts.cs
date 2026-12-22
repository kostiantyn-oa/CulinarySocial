namespace CulinarySocial.Domain.Users;

/// <summary>Посилання на соцмережу: одне на кожен тип (ключ — UserId + Type).</summary>
public sealed class UserSocialLink
{
    private UserSocialLink() { } // для EF Core

    internal UserSocialLink(Guid userId, SocialLinkType type, string url)
    {
        UserId = userId;
        Type = type;
        Url = url;
    }

    public Guid UserId { get; private set; }
    public SocialLinkType Type { get; private set; }
    public string Url { get; private set; } = null!;

    internal void SetUrl(string url) => Url = url;
}

/// <summary>Харчовий профіль: алерген, якого користувач уникає. Завжди приватний.</summary>
public sealed class UserAllergen
{
    private UserAllergen() { }

    internal UserAllergen(Guid userId, Guid allergenId)
    {
        UserId = userId;
        AllergenId = allergenId;
    }

    public Guid UserId { get; private set; }
    public Guid AllergenId { get; private set; }
}

/// <summary>Харчовий профіль: дієта, якої дотримується користувач.</summary>
public sealed class UserDiet
{
    private UserDiet() { }

    internal UserDiet(Guid userId, Diet diet)
    {
        UserId = userId;
        Diet = diet;
    }

    public Guid UserId { get; private set; }
    public Diet Diet { get; private set; }
}

/// <summary>Харчовий профіль: нелюбимий інгредієнт (не алерген — просто «не їм»).</summary>
public sealed class UserDislikedIngredient
{
    private UserDislikedIngredient() { }

    internal UserDislikedIngredient(Guid userId, Guid ingredientId)
    {
        UserId = userId;
        IngredientId = ingredientId;
    }

    public Guid UserId { get; private set; }
    public Guid IngredientId { get; private set; }
}
