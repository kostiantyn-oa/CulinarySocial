using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Application.Tests.Features.Assistant;

public sealed class ReplacementCheckerTests
{
    private static readonly Unit Gram = new("грам", "г", UnitGroup.Mass, 1);
    private static readonly Unit Tablespoon = new("столова ложка", "ст. л.", UnitGroup.Volume, 15);
    private static readonly CatalogProduct Almond = Product("Мигдаль", true, "nuts");
    private static readonly CatalogProduct OatMilk = Product("Вівсяне молоко", true, "gluten");
    private static readonly CatalogProduct Milk = Product("Молоко", false, "milk");
    private static readonly ProductCatalog Catalog = new([Almond, OatMilk, Milk]);

    private static CatalogProduct Product(string name, bool isVegan, string allergen)
        => new(Guid.CreateVersion7(), name, [name + " синонім"], new ProductFacts(isVegan, true, [allergen]));

    private static ReplacementChecker Checker(params string[] allergens) => new(Catalog, [Gram, Tablespoon], new EaterProfile(allergens, []));
    private static AiReplacement Option(string name, decimal? amount = 100, string? unit = "г") => new(name, amount, unit, "Смак зміниться.");

    [Fact]
    public void KnownProduct_IsMatched_IgnoringWordOrder()
    {
        var result = Checker().Check(Option("молоко вівсяне"), _ => true)!;
        result.IngredientId.ShouldBe(OatMilk.Id);
        result.Name.ShouldBe("Вівсяне молоко");
        result.AllergenSlugs.ShouldHaveSingleItem().ShouldBe("gluten");
    }

    [Fact]
    public void Synonym_IsMatched() => Checker().Check(Option("Мигдаль синонім"), _ => true)!.IngredientId.ShouldBe(Almond.Id);

    [Fact]
    public void UserAllergen_IsRejected() => (Checker("nuts").Check(Option("Мигдаль"), _ => true) is null).ShouldBeTrue();

    [Fact]
    public void ScenarioCondition_IsApplied() => (Checker().Check(Option("Мигдаль"), p => p.Id != Almond.Id) is null).ShouldBeTrue();

    [Fact]
    public void UnknownProduct_HasNoId()
    {
        var result = Checker("nuts").Check(Option("горіхова суміш «Мікс»"), _ => true)!;
        (result.IngredientId is null).ShouldBeTrue();
        result.AllergenSlugs.Count.ShouldBe(0);
    }

    [Theory]
    [InlineData("ст.л.")]
    [InlineData("Ст. л.")]
    [InlineData("столова ложка")]
    public void Unit_IsRecognized(string unit) => Checker().Check(Option("Мигдаль", 2, unit), _ => true)!.Unit!.Id.ShouldBe(Tablespoon.Id);

    [Fact]
    public void UnknownUnit_OrNoEffect_IsNotUsable()
    {
        Checker().IsUsable(Option("Мигдаль", 2, "жменя")).ShouldBeFalse();
        Checker().IsUsable(new AiReplacement("Мигдаль", 2, "г", " ")).ShouldBeFalse();
        Checker().IsUsable(Option("Мигдаль", null, null)).ShouldBeTrue(); // «за смаком»
    }

    [Fact]
    public void DietViolation_IsMarked_NotRejected()
    {
        var checker = new ReplacementChecker(Catalog, [Gram], new EaterProfile([], [Diet.Vegan]));
        checker.Check(Option("Молоко"), _ => true)!.ViolatesDiet.ShouldBeTrue();
    }
}
