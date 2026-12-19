namespace CulinarySocial.Domain.Dictionaries;

/// <summary>Категорія рецепта: сніданок, суп, десерт…</summary>
public sealed class Category : DictionaryItem
{
    private Category() { }

    public Category(string name, string? slug = null, int sortOrder = 0) : base(name, slug, sortOrder) { }
}
