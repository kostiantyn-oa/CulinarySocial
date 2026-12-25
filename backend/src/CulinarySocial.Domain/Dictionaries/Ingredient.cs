using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Dictionaries;

/// <summary>
/// Інгредієнт довідника. На його прапорцях тримаються алергени й мітки дієт рецепта,
/// пошук за залишками (IsBasic — сіль, олія, вода) і групування списку покупок (Category).
/// </summary>
public sealed class Ingredient : AuditableEntity
{
    private readonly List<Allergen> _allergens = [];

    private Ingredient() { } // для EF Core

    private Ingredient(string name, Guid? categoryId, IngredientStatus status, Guid? suggestedByUserId)
    {
        Rename(name);
        CategoryId = categoryId;
        Status = status;
        SuggestedByUserId = suggestedByUserId;
    }

    public string Name { get; private set; } = null!;
    /// <summary>Інші назви для пошуку: «картопля» — «бульба», «картоплі».</summary>
    public List<string> Synonyms { get; private set; } = [];
    public Guid? CategoryId { get; private set; }
    public bool IsVegan { get; private set; }
    public bool IsVegetarian { get; private set; }
    /// <summary>Базовий продукт (сіль, олія, вода, цукор) — не враховується в пошуку за залишками.</summary>
    public bool IsBasic { get; private set; }
    public IngredientStatus Status { get; private set; }
    public Guid? SuggestedByUserId { get; private set; }
    public Guid? MergedIntoId { get; private set; }

    public IReadOnlyCollection<Allergen> Allergens => _allergens.AsReadOnly();

    /// <summary>Затверджений інгредієнт (початкові дані, адмінка).</summary>
    public static Ingredient Create(string name, Guid categoryId, bool isVegan, bool isVegetarian, bool isBasic)
    {
        var ingredient = new Ingredient(name, categoryId, IngredientStatus.Approved, null);
        ingredient.SetDietFlags(isVegan, isVegetarian, isBasic);
        return ingredient;
    }

    /// <summary>Пропозиція автора рецепта: лише назва; категорію та прапорці заповнює модератор.</summary>
    public static Ingredient Suggest(string name, Guid suggestedByUserId)
        => new(name, null, IngredientStatus.Pending, suggestedByUserId);

    /// <summary>Назва з великої літери, без зайвих пробілів: « борошно  пшеничне » → «Борошно пшеничне».</summary>
    public static string NormalizeName(string name)
    {
        var collapsed = string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return collapsed.Length == 0 ? collapsed : char.ToUpperInvariant(collapsed[0]) + collapsed[1..];
    }

    public void Rename(string name)
    {
        var normalized = NormalizeName(name);
        if (normalized.Length == 0)
        {
            throw new DomainException("Назва інгредієнта не може бути порожньою.");
        }
        if (normalized.Length > DictionaryConstraints.NameMaxLength)
        {
            throw new DomainException($"Назва інгредієнта — не більше {DictionaryConstraints.NameMaxLength} символів.");
        }

        Name = normalized;
    }

    /// <summary>Веганське завжди й вегетаріанське — інваріант, щоб мітки дієт не суперечили одна одній.</summary>
    public void SetDietFlags(bool isVegan, bool isVegetarian, bool isBasic)
    {
        IsVegan = isVegan;
        IsVegetarian = isVegan || isVegetarian;
        IsBasic = isBasic;
    }

    public void SetCategory(Guid categoryId) => CategoryId = categoryId;

    public void SetSynonyms(IEnumerable<string> synonyms)
    {
        Synonyms = synonyms
            .Select(s => s.Trim().ToLowerInvariant())
            .Where(s => s.Length is > 0 and <= DictionaryConstraints.SynonymMaxLength)
            .Distinct()
            .Take(DictionaryConstraints.MaxSynonyms)
            .ToList();
    }

    public void SetAllergens(IEnumerable<Allergen> allergens)
    {
        _allergens.Clear();
        _allergens.AddRange(allergens.DistinctBy(a => a.Id));
    }

    public void Approve(Guid categoryId)
    {
        EnsurePending();
        CategoryId = categoryId;
        Status = IngredientStatus.Approved;
    }

    public void Reject()
    {
        EnsurePending();
        Status = IngredientStatus.Rejected;
    }

    /// <summary>Адміністратор додає продукт, який модератор колись відхилив: та сама назва — той самий запис.</summary>
    public void Reinstate(Guid categoryId)
    {
        if (Status != IngredientStatus.Rejected)
        {
            throw new DomainException("Повернути можна лише відхилений інгредієнт.");
        }

        CategoryId = categoryId;
        Status = IngredientStatus.Approved;
    }

    /// <summary>Пропозиція виявилась дублікатом: рецепти буде переведено на наявний інгредієнт.</summary>
    public void MergeInto(Guid targetIngredientId)
    {
        EnsurePending();
        if (targetIngredientId == Id)
        {
            throw new DomainException("Інгредієнт не можна об'єднати сам із собою.");
        }

        MergedIntoId = targetIngredientId;
        Status = IngredientStatus.Merged;
    }

    private void EnsurePending()
    {
        if (Status != IngredientStatus.Pending)
        {
            throw new DomainException("Рішення можна ухвалити лише щодо пропозиції, що очікує розгляду.");
        }
    }
}
