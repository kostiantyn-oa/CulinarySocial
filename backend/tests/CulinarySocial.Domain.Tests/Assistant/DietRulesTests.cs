using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Assistant;

public sealed class DietRulesTests
{
    private static readonly ProductFacts Milk = new(false, true, ["milk"]);
    private static readonly ProductFacts Honey = new(false, true, []);
    private static readonly ProductFacts Flour = new(true, true, ["gluten"]);
    private static readonly ProductFacts Beef = new(false, false, []);

    private static bool Suits(AdaptationDiet diet, ProductFacts product, EaterProfile? eater = null)
        => DietRules.IsSuitable(diet, product, eater ?? EaterProfile.Empty);

    [Fact]
    public void Vegan_RejectsMilkAndHoney()
    {
        Suits(AdaptationDiet.Vegan, Milk).ShouldBeFalse();
        Suits(AdaptationDiet.Vegan, Honey).ShouldBeFalse();
        Suits(AdaptationDiet.Vegan, Flour).ShouldBeTrue();
    }

    [Fact]
    public void Lenten_IsSameAsVegan()
    {
        foreach (var product in new[] { Milk, Honey, Flour, Beef })
        {
            Suits(AdaptationDiet.Lenten, product).ShouldBe(Suits(AdaptationDiet.Vegan, product));
        }
    }

    [Fact]
    public void Vegetarian_AllowsMilk_RejectsBeef()
    {
        Suits(AdaptationDiet.Vegetarian, Milk).ShouldBeTrue();
        Suits(AdaptationDiet.Vegetarian, Beef).ShouldBeFalse();
    }

    [Fact]
    public void GlutenAndLactose_AreCheckedByAllergens()
    {
        Suits(AdaptationDiet.GlutenFree, Flour).ShouldBeFalse();
        Suits(AdaptationDiet.LactoseFree, Milk).ShouldBeFalse();
        Suits(AdaptationDiet.LactoseFree, Flour).ShouldBeTrue();
    }

    [Fact]
    public void MyProfile_ChecksAllergensAndDiets()
    {
        var eater = new EaterProfile(["gluten"], [Diet.Vegetarian]);
        Suits(AdaptationDiet.MyProfile, Flour, eater).ShouldBeFalse(); // алерген
        Suits(AdaptationDiet.MyProfile, Beef, eater).ShouldBeFalse(); // дієта
        Suits(AdaptationDiet.MyProfile, Milk, eater).ShouldBeTrue();
    }
}
