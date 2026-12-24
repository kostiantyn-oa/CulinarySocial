using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Chefs;

/// <summary>Готовий перелік спеціалізацій (рішення етапу 8): фільтр на сторінці «Кухарі» працює точно.</summary>
public enum ChefSpecialization
{
    Baking,
    Desserts,
    Meat,
    Fish,
    Soups,
    Salads,
    Grill,
    Vegetarian,
    Vegan,
    Healthy,
    Kids,
    Ukrainian,
    WorldCuisine,
    Drinks,
}

public static class ChefConstraints
{
    public const int MaxSpecializations = 3;
    public const int ExperienceMaxLength = 200;
    public const int WorkplaceMaxLength = 150;
}

/// <summary>Додаткові поля профілю верифікованого кухаря. З'являється, коли модератор схвалює заявку.</summary>
public sealed class ChefProfile
{
    private ChefProfile() { } // для EF Core

    public ChefProfile(Guid userId, DateTimeOffset verifiedAt)
    {
        UserId = userId;
        VerifiedAt = verifiedAt;
    }

    public Guid UserId { get; private set; }
    /// <summary>Назви ChefSpecialization: у PostgreSQL — text[], читабельний і зручний для фільтра</summary>
    public List<string> Specializations { get; private set; } = [];
    public string? Experience { get; private set; }
    public string? Workplace { get; private set; }
    public DateTimeOffset VerifiedAt { get; private set; }

    public void Update(IReadOnlyCollection<ChefSpecialization> specializations, string? experience, string? workplace)
    {
        var distinct = specializations.Distinct().ToList();
        if (distinct.Count > ChefConstraints.MaxSpecializations)
        {
            throw new DomainException($"Спеціалізацій — не більше {ChefConstraints.MaxSpecializations}.");
        }

        Experience = Limit(experience, ChefConstraints.ExperienceMaxLength, "Досвід");
        Workplace = Limit(workplace, ChefConstraints.WorkplaceMaxLength, "Місце роботи");
        Specializations = distinct.Order().Select(s => s.ToString()).ToList();
    }

    private static string? Limit(string? value, int maxLength, string field)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        return trimmed?.Length > maxLength ? throw new DomainException($"{field} — не більше {maxLength} символів.") : trimmed;
    }
}
