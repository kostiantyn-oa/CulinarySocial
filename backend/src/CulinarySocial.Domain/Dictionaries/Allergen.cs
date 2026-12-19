namespace CulinarySocial.Domain.Dictionaries;

/// <summary>
/// Алерген (14 основних за Регламентом ЄС 1169/2011). Slug — стабільний код (gluten, milk…):
/// за ним виводяться мітки «без глютену», «без лактози».
/// </summary>
public sealed class Allergen : DictionaryItem
{
    public const string GlutenSlug = "gluten";
    public const string MilkSlug = "milk";

    private Allergen() { }

    public Allergen(string name, string slug, int sortOrder = 0) : base(name, slug, sortOrder) { }
}
