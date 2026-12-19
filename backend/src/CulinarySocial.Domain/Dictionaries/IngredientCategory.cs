namespace CulinarySocial.Domain.Dictionaries;

/// <summary>Категорія інгредієнта (овочі, молочне, бакалія…) — за нею групується список покупок.</summary>
public sealed class IngredientCategory : DictionaryItem
{
    private IngredientCategory() { }

    public IngredientCategory(string name, string? slug = null, int sortOrder = 0) : base(name, slug, sortOrder) { }
}
