using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Collections;

/// <summary>
/// Колекція рецептів користувача. «Збережене» (IsDefault) є в кожного: її не можна ні видалити,
/// ні перейменувати. Видалення — справжнє, а не м'яке: це особиста добірка, на неї ніхто не посилається.
/// </summary>
public sealed class Collection : AuditableEntity
{
    private Collection() { } // для EF Core

    private Collection(Guid userId, string name, bool isDefault)
    {
        UserId = userId;
        Name = name;
        IsDefault = isDefault;
    }

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    /// <summary>null — показуємо фото першого рецепта (специфікація)</summary>
    public Guid? CoverId { get; private set; }
    public bool IsPublic { get; private set; }
    public bool IsDefault { get; private set; }

    public static Collection CreateDefault(Guid userId) => new(userId, CollectionConstraints.DefaultName, isDefault: true);

    public static Collection Create(Guid userId, string name, string? description, Guid? coverId, bool isPublic)
    {
        var collection = new Collection(userId, string.Empty, isDefault: false);
        collection.Update(name, description, coverId, isPublic);
        return collection;
    }

    public void Update(string name, string? description, Guid? coverId, bool isPublic)
    {
        var trimmedName = name.Trim();
        if (trimmedName.Length is 0 or > CollectionConstraints.NameMaxLength)
        {
            throw new DomainException($"Назва колекції — від 1 до {CollectionConstraints.NameMaxLength} символів.");
        }
        if (IsDefault && trimmedName != Name)
        {
            throw new DomainException($"Колекцію «{CollectionConstraints.DefaultName}» не можна перейменувати.");
        }

        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (trimmedDescription?.Length > CollectionConstraints.DescriptionMaxLength)
        {
            throw new DomainException($"Опис колекції — не більше {CollectionConstraints.DescriptionMaxLength} символів.");
        }

        Name = trimmedName;
        Description = trimmedDescription;
        CoverId = coverId;
        IsPublic = isPublic;
    }

    public void EnsureCanBeDeleted()
    {
        if (IsDefault)
        {
            throw new DomainException($"Колекцію «{CollectionConstraints.DefaultName}» не можна видалити.");
        }
    }
}
