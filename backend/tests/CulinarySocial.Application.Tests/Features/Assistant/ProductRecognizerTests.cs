using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Domain.Assistant;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Assistant;

public sealed class ProductRecognizerTests
{
    private static readonly CatalogProduct Milk = Product("Молоко");
    private static readonly CatalogProduct Egg = Product("Яйце куряче", "яйця");
    private static readonly ProductCatalog Catalog = new([Milk, Egg]);

    private static CatalogProduct Product(string name, params string[] synonyms)
        => new(Guid.CreateVersion7(), name, synonyms, new ProductFacts(true, true, []));

    [Theory]
    [InlineData("молоко, яйця")]
    [InlineData("Молоко; яйця.")]
    [InlineData("молоко\nяйця\n")]
    public void SimpleList_IsReadWithoutAi(string text) => ProductRecognizer.TryReadList(text, Catalog)!.Count.ShouldBe(2);

    [Theory]
    [InlineData("молоко, пів пачки масла")]
    [InlineData("є трохи молока")]
    [InlineData(" , ")]
    public void FreeText_NeedsAi(string text) => (ProductRecognizer.TryReadList(text, Catalog) is null).ShouldBeTrue();

    [Fact]
    public void Match_SplitsKnownAndUnknown_WithoutDuplicates()
    {
        var (products, unknown) = ProductRecognizer.Match(["молоко", "Молоко", null, " ", "кімчі", "Кімчі"], Catalog);
        products.Count.ShouldBe(1);
        unknown.ShouldHaveSingleItem().ShouldBe("кімчі");
    }
}
