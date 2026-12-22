using CulinarySocial.Domain.Adaptations;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Adaptations;

public sealed class RecipeAdaptationTests
{
    private static readonly Unit Gram = new("грам", "г", UnitGroup.Mass, 1);
    private static readonly Unit Piece = new("штука", "шт.", UnitGroup.Piece, 1);
    private static readonly Guid OatMilk = Guid.CreateVersion7();

    /// <summary>Рецепт на 4 порції: 200 г борошна і 2 яйця.</summary>
    private static Recipe NewRecipe(int servings = 4)
    {
        var recipe = Recipe.CreateDraft(Guid.CreateVersion7(), "Млинці", "mlyntsi");
        recipe.UpdateDetails(new RecipeDetails("Млинці", null, null, null, null, Difficulty.Easy, null, null, servings, null));
        recipe.SetIngredientGroups([new IngredientGroupInput(null, null,
        [
            new RecipeIngredientInput(null, Guid.CreateVersion7(), 200, Gram.Id, null, false, true),
            new RecipeIngredientInput(null, Guid.CreateVersion7(), 2, Piece.Id, null, false, true),
        ])]);
        return recipe;
    }

    private static ReplacementInput Replace(Guid rowId, decimal? amount = 100) => new(rowId, OatMilk, amount, amount is null ? null : Gram.Id, "Смак м'якший.");

    private static RecipeAdaptation NewAdaptation(IReadOnlyList<ReplacementInput> replacements, int servings = 4, string? notes = null)
        => RecipeAdaptation.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), 1, 4, "без глютену", servings, notes, replacements);

    [Fact]
    public void Create_WithoutChanges_Fails()
        => Should.Throw<DomainException>(() => NewAdaptation([]));

    [Fact]
    public void Create_OnlyServingsOrNotes_IsEnough()
    {
        NewAdaptation([], servings: 8).Servings.ShouldBe(8);
        NewAdaptation([], notes: " менше солі ").Notes.ShouldBe("менше солі");
    }

    [Fact]
    public void TwoReplacementsForOneRow_Fail()
    {
        var row = Guid.CreateVersion7();
        Should.Throw<DomainException>(() => NewAdaptation([Replace(row), Replace(row)]));
    }

    [Fact]
    public void AmountWithoutUnit_Fails()
        => Should.Throw<DomainException>(() => NewAdaptation([new ReplacementInput(Guid.CreateVersion7(), OatMilk, 5, null, null)]));

    [Fact]
    public void Update_KeepsRowsThatStay()
    {
        var (first, second) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var adaptation = NewAdaptation([Replace(first), Replace(second)]);
        var kept = adaptation.Replacements.First(r => r.OriginalRecipeIngredientId == first).Id;

        adaptation.Update("нова назва", 4, null, [Replace(first, 150)]);

        adaptation.Replacements.Count.ShouldBe(1);
        adaptation.Replacements.First().Id.ShouldBe(kept);
        adaptation.Replacements.First().Amount.ShouldBe(150m);
    }

    [Fact]
    public void Outdated_UntilOriginalAccepted()
    {
        var adaptation = NewAdaptation([Replace(Guid.CreateVersion7())]);
        adaptation.IsOutdated(1).ShouldBeFalse();
        adaptation.IsOutdated(3).ShouldBeTrue();
        adaptation.AcceptOriginal(3);
        adaptation.IsOutdated(3).ShouldBeFalse();
    }

    [Fact]
    public void Merge_ReplacesAndScales()
    {
        var recipe = NewRecipe();
        var rows = recipe.AllIngredients.ToList();
        var merged = AdaptationMerger.Merge(NewAdaptation([Replace(rows[0].Id)], servings: 8), recipe, [Gram, Piece]);

        merged[rows[0].Id].IsReplaced.ShouldBeTrue();
        merged[rows[0].Id].IngredientId.ShouldBe(OatMilk);
        merged[rows[0].Id].Quantity.Amount.ShouldBe(200m);
        merged[rows[0].Id].OriginalQuantity.Amount.ShouldBe(400m);
        merged[rows[1].Id].IsReplaced.ShouldBeFalse();
        merged[rows[1].Id].Quantity.Amount.ShouldBe(4m);
    }

    [Fact]
    public void Merge_AuthorChangedServings_ReplacementStaysCorrect()
    {
        // заміну збережено для 4 порцій (100 г), а рецепт тепер — на 2 порції
        var recipe = NewRecipe(servings: 2);
        var rows = recipe.AllIngredients.ToList();
        var merged = AdaptationMerger.Merge(NewAdaptation([Replace(rows[0].Id)]), recipe, [Gram, Piece]);

        merged[rows[0].Id].Quantity.Amount.ShouldBe(100m);
        merged[rows[1].Id].Quantity.Amount.ShouldBe(4m);
    }
}
