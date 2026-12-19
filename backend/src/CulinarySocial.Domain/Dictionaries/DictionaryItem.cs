using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Dictionaries;

/// <summary>
/// Простий довідник: назва, slug для URL і фільтрів (?cuisine=italiiska) та порядок у списках.
/// Кухні, категорії, теги, категорії інгредієнтів, алергени.
/// </summary>
public abstract class DictionaryItem : Entity
{
    protected DictionaryItem() { } // для EF Core

    protected DictionaryItem(string name, string? slug, int sortOrder)
    {
        Rename(name, slug);
        SortOrder = sortOrder;
    }

    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public int SortOrder { get; private set; }

    public void Rename(string name, string? slug = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Назва не може бути порожньою.");
        }

        Name = name.Trim();
        Slug = string.IsNullOrWhiteSpace(slug) ? Transliteration.Slugify(Name) : slug.Trim().ToLowerInvariant();

        if (Slug.Length == 0)
        {
            throw new DomainException("Не вдалося утворити slug із назви.");
        }
    }

    public void SetSortOrder(int sortOrder) => SortOrder = sortOrder;
}
