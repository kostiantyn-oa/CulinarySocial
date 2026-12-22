using CulinarySocial.Domain.Assistant;

namespace CulinarySocial.Application.Features.Assistant.Common;

internal sealed record CatalogProduct(Guid Id, string Name, IReadOnlyList<string> Synonyms, ProductFacts Facts);

/// <summary>
/// Довідник у пам'яті для зіставлення назв, які повернув ШІ. Порядок слів, регістр і вид апострофа
/// не важливі: «молоко вівсяне» = «Вівсяне молоко». Нечіткого пошуку немає навмисно —
/// помилково «впізнаний» продукт міг би приховати алерген.
/// </summary>
internal sealed class ProductCatalog
{
    private readonly Dictionary<string, CatalogProduct> _byKey = [];

    public ProductCatalog(IReadOnlyList<CatalogProduct> products)
    {
        Products = products;
        foreach (var product in products)
        {
            _byKey.TryAdd(Key(product.Name), product);
        }
        // синоніми — після всіх назв: назва важливіша за чужий синонім
        foreach (var product in products)
        {
            foreach (var synonym in product.Synonyms)
            {
                _byKey.TryAdd(Key(synonym), product);
            }
        }
    }

    public IReadOnlyList<CatalogProduct> Products { get; }

    public CatalogProduct? Find(string name) => _byKey.GetValueOrDefault(Key(name));

    private static string Key(string name)
        => string.Join(' ', name.ToLowerInvariant()
            .Replace('’', '\'').Replace('ʼ', '\'').Replace('`', '\'')
            .Split([' ', ',', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
            .Order(StringComparer.Ordinal));
}
