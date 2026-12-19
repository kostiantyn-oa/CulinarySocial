using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Dictionaries;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Dictionaries;

public sealed class IngredientTests
{
    [Fact]
    public void Create_VeganIsAlwaysVegetarian()
    {
        var tofu = Ingredient.Create("тофу", Guid.CreateVersion7(), isVegan: true, isVegetarian: false, isBasic: false);

        tofu.IsVegetarian.ShouldBeTrue();
        tofu.Status.ShouldBe(IngredientStatus.Approved);
    }

    [Theory]
    [InlineData("  борошно   пшеничне ", "Борошно пшеничне")]
    [InlineData("яйце", "Яйце")]
    public void Name_IsNormalized(string input, string expected)
        => Ingredient.Create(input, Guid.CreateVersion7(), false, false, false).Name.ShouldBe(expected);

    [Fact]
    public void Suggest_IsPendingWithoutCategory()
    {
        var userId = Guid.CreateVersion7();
        var suggestion = Ingredient.Suggest("Юзу", userId);

        suggestion.Status.ShouldBe(IngredientStatus.Pending);
        suggestion.CategoryId.ShouldBeNull();
        suggestion.SuggestedByUserId.ShouldBe(userId);
    }

    [Fact]
    public void Approve_Pending_SetsCategory()
    {
        var suggestion = Ingredient.Suggest("Юзу", Guid.CreateVersion7());
        var categoryId = Guid.CreateVersion7();

        suggestion.Approve(categoryId);

        suggestion.Status.ShouldBe(IngredientStatus.Approved);
        suggestion.CategoryId.ShouldBe(categoryId);
    }

    [Fact]
    public void Approve_AlreadyApproved_Throws()
    {
        var salt = Ingredient.Create("Сіль", Guid.CreateVersion7(), true, true, true);

        Should.Throw<DomainException>(() => salt.Approve(Guid.CreateVersion7()));
    }

    [Fact]
    public void MergeInto_Self_Throws()
    {
        var suggestion = Ingredient.Suggest("Картопелька", Guid.CreateVersion7());

        Should.Throw<DomainException>(() => suggestion.MergeInto(suggestion.Id));
    }

    [Fact]
    public void SetSynonyms_NormalizesAndDeduplicates()
    {
        var potato = Ingredient.Create("Картопля", Guid.CreateVersion7(), true, true, false);

        potato.SetSynonyms([" Бульба", "бульба", "", "картопелька"]);

        potato.Synonyms.ShouldBe(new[] { "бульба", "картопелька" });
    }
}
