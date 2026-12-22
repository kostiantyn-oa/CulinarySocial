using CulinarySocial.Domain.Recipes;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Recipes;

public sealed class LeftoversMatcherTests
{
    private static readonly Guid Flour = Guid.CreateVersion7();
    private static readonly Guid Milk = Guid.CreateVersion7();
    private static readonly Guid Egg = Guid.CreateVersion7();
    private static readonly Guid Berry = Guid.CreateVersion7();
    private static readonly Guid Salt = Guid.CreateVersion7();

    private static LeftoversIngredient MainRow(Guid id) => new(id, true, false, false);
    private static LeftoversIngredient PlainRow(Guid id) => new(id, false, false, false);
    private static readonly LeftoversIngredient SaltRow = new(Salt, false, false, true);

    private static LeftoversMatch? Match(LeftoversIngredient[] recipe, Guid[] have, bool hasBasics = true)
        => LeftoversMatcher.Match(recipe, have.ToHashSet(), hasBasics);

    [Fact]
    public void AllMainPresent_NothingMissing()
    {
        var match = Match([MainRow(Flour), MainRow(Milk), PlainRow(Berry), SaltRow], [Flour, Milk])!;
        match.Missing.Count.ShouldBe(0); // ягоди — не основний, сіль — базова
        match.Required.ShouldBe(2);
    }

    [Fact]
    public void OneMissing_IsListed()
    {
        var match = Match([MainRow(Flour), MainRow(Milk), MainRow(Egg)], [Flour, Milk])!;
        match.Missing.ShouldHaveSingleItem().ShouldBe(Egg);
        match.Matched.ShouldBe(2);
    }

    [Fact]
    public void ThreeMissing_DoesNotMatch()
        => (Match([MainRow(Flour), MainRow(Milk), MainRow(Egg), MainRow(Berry)], [Flour]) is null).ShouldBeTrue();

    [Fact]
    public void NoMainMarked_AllRequiredCount()
        => Match([PlainRow(Flour), PlainRow(Milk)], [Flour])!.Missing.ShouldHaveSingleItem().ShouldBe(Milk);

    [Fact]
    public void Optional_IsIgnored()
        => Match([MainRow(Flour), new LeftoversIngredient(Berry, true, true, false)], [Flour])!.Missing.Count.ShouldBe(0);

    [Fact]
    public void WithoutBasics_SaltIsMissing()
        => Match([MainRow(Flour), SaltRow], [Flour], hasBasics: false)!.Missing.ShouldHaveSingleItem().ShouldBe(Salt);

    [Fact]
    public void WithoutBasics_SaltInList_IsEnough()
        => Match([MainRow(Flour), SaltRow], [Flour, Salt], hasBasics: false)!.Missing.Count.ShouldBe(0);

    [Fact]
    public void OnlyBasicsMatched_DoesNotMatch() => (Match([MainRow(Flour), SaltRow], [Salt]) is null).ShouldBeTrue();

    [Fact]
    public void SameProductInTwoGroups_CountsOnce()
        => Match([MainRow(Flour), PlainRow(Flour), MainRow(Milk)], [Flour, Milk])!.Required.ShouldBe(2);
}
