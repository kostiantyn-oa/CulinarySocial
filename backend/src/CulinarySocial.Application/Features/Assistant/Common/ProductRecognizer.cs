using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Application.Features.Assistant.Common;

public sealed record RecognizedProductDto(Guid Id, string Name);

/// <param name="Meta">null — ШІ не знадобився: усі назви знайшов код</param>
/// <param name="Products">Продукти з довідника — для підтвердження й пошуку за залишками</param>
/// <param name="Unknown">Назви, яких у довіднику немає</param>
public sealed record RecognizedProductsDto(AssistantMeta? Meta, IReadOnlyList<RecognizedProductDto> Products, IReadOnlyList<string> Unknown);

/// <summary>Зіставлення назв (із тексту користувача або від ШІ) з довідником.</summary>
internal static class ProductRecognizer
{
    private const int NameMaxLength = 100;
    private const int MaxUnknown = 15;

    public static (IReadOnlyList<CatalogProduct> Products, IReadOnlyList<string> Unknown) Match(IEnumerable<string?> names, ProductCatalog catalog)
    {
        var products = new List<CatalogProduct>();
        var unknown = new List<string>();
        foreach (var name in names.Where(n => !string.IsNullOrWhiteSpace(n) && n.Length <= NameMaxLength).Select(n => n!.Trim()))
        {
            if (catalog.Find(name) is { } product)
            {
                products.Add(product);
            }
            else
            {
                unknown.Add(name);
            }
        }
        return (products.DistinctBy(p => p.Id).Take(RecipeConstraints.MaxIngredients / 2).ToList(),
            unknown.Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxUnknown).ToList());
    }

    /// <summary>
    /// «молоко, яйця, сир» — перелік, який код розбере сам. null — є щось невідоме («пів пачки масла»),
    /// тоді весь текст читає ШІ.
    /// </summary>
    public static IReadOnlyList<CatalogProduct>? TryReadList(string text, ProductCatalog catalog)
    {
        var parts = text.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.TrimEnd('.'))
            .ToList();
        var (products, unknown) = Match(parts, catalog);
        return products.Count > 0 && unknown.Count == 0 ? products : null;
    }

    public static RecognizedProductsDto ToDto(AssistantMeta? meta, IReadOnlyList<CatalogProduct> products, IReadOnlyList<string> unknown)
        => new(meta, products.Select(p => new RecognizedProductDto(p.Id, p.Name)).ToList(), unknown);
}
