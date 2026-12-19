namespace CulinarySocial.Domain.Dictionaries;

/// <summary>Тег рецепта або сету меню: «на швидку руку», «святкове», «пісне»…</summary>
public sealed class Tag : DictionaryItem
{
    private Tag() { }

    public Tag(string name, string? slug = null, int sortOrder = 0) : base(name, slug, sortOrder) { }
}
