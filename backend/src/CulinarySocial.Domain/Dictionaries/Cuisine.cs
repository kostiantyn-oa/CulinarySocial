namespace CulinarySocial.Domain.Dictionaries;

/// <summary>Кухня: українська, італійська, японська…</summary>
public sealed class Cuisine : DictionaryItem
{
    private Cuisine() { }

    public Cuisine(string name, string? slug = null, int sortOrder = 0) : base(name, slug, sortOrder) { }
}
