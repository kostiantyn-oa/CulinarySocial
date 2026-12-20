using CulinarySocial.Domain.Recipes;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Recipes;

public sealed class DietLabelsTests
{
    private static IngredientFacts Facts(bool vegan, bool vegetarian, params string[] allergens)
        => new(Guid.CreateVersion7(), vegan, vegetarian, allergens);

    [Fact]
    public void AllVegan_IsVeganAndVegetarian()
    {
        var labels = DietLabels.Calculate([Facts(true, true), Facts(true, true)]);

        labels.IsVegan.ShouldBeTrue();
        labels.IsVegetarian.ShouldBeTrue();
    }

    [Fact]
    public void OneDairy_IsVegetarianButNotVeganNorLactoseFree()
    {
        var labels = DietLabels.Calculate([Facts(true, true), Facts(false, true, "milk")]);

        labels.IsVegan.ShouldBeFalse();
        labels.IsVegetarian.ShouldBeTrue();
        labels.IsLactoseFree.ShouldBeFalse();
        labels.IsGlutenFree.ShouldBeTrue();
    }

    [Fact]
    public void Meat_IsNeither() => DietLabels.Calculate([Facts(false, false)]).IsVegetarian.ShouldBeFalse();

    [Fact]
    public void Allergens_AreUnionSortedDistinct()
        => DietLabels.Calculate([Facts(true, true, "soy", "gluten"), Facts(false, true, "gluten", "eggs")])
            .AllergenSlugs.ShouldBe(new[] { "eggs", "gluten", "soy" }, ignoreOrder: false);

    [Fact]
    public void NoIngredients_NoLabels() => DietLabels.Calculate([]).ShouldBe(DietLabels.None);
}
