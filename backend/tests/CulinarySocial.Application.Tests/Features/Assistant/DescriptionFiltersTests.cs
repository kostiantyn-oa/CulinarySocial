using CulinarySocial.Application.Features.Assistant;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipes;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Recipes;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Assistant;

public sealed class DescriptionFiltersTests
{
    private static readonly CatalogProduct Pumpkin = new(Guid.CreateVersion7(), "Гарбуз", [], new ProductFacts(true, true, []));
    private static readonly DescriptionAnswer Empty = new(null, null, null, null, null, null, null, null, null, null);

    private static DescriptionFiltersDto Build(DescriptionAnswer answer) => DescriptionFilters.Build(
        new AssistantMeta(Guid.Empty, false, true, 1), answer, new ProductCatalog([Pumpkin]),
        [new NamedCode("supy", "Супи")], [new NamedCode("italiiska", "Італійська")], [new NamedCode("pisne", "Пісне")], [new NamedCode("milk", "Молоко (лактоза)")]);

    [Fact]
    public void KnownCodesAndNames_AreAccepted()
    {
        var result = Build(Empty with { Category = "supy", Cuisine = "італійська", Difficulty = "easy", MaxMinutes = 30, Diet = ["vegan"], WithoutAllergens = ["milk"], Include = ["гарбуз"] });
        result.Category.ShouldBe("supy");
        result.Cuisine.ShouldBe("italiiska");
        result.Difficulty.ShouldBe(Difficulty.Easy);
        result.MaxMinutes.ShouldBe(30);
        result.Diet.ShouldHaveSingleItem().ShouldBe(DietFilter.Vegan);
        result.WithoutAllergens.ShouldHaveSingleItem().ShouldBe("milk");
        result.Include.ShouldHaveSingleItem().ShouldBe(Pumpkin.Id);
    }

    [Fact]
    public void Garbage_IsDropped_NotFailed()
    {
        var result = Build(Empty with { Category = "pizza", Difficulty = "7", MaxMinutes = -5, Diet = ["keto", null], WithoutAllergens = ["все"], Include = ["драконяче м'ясо"], Q = new string('а', 200) });
        (result.Category is null).ShouldBeTrue();
        (result.Difficulty is null).ShouldBeTrue();
        (result.MaxMinutes is null).ShouldBeTrue();
        (result.Q is null).ShouldBeTrue();
        result.Diet.Count.ShouldBe(0);
        result.WithoutAllergens.Count.ShouldBe(0);
        result.Include.Count.ShouldBe(0);
        result.Unknown.ShouldHaveSingleItem().ShouldBe("драконяче м'ясо");
    }

    [Fact]
    public void SameProductInBothLists_StaysIncluded()
    {
        var result = Build(Empty with { Include = ["гарбуз"], Exclude = ["гарбуз"] });
        result.Include.Count.ShouldBe(1);
        result.Exclude.Count.ShouldBe(0);
    }
}
