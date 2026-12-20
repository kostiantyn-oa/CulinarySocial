using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Recipes;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Recipes;

public sealed class RecipeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid Flour = Guid.CreateVersion7();
    private static readonly Guid Egg = Guid.CreateVersion7();
    private static readonly Guid Gram = Guid.CreateVersion7();

    private static Recipe NewDraft() => Recipe.CreateDraft(Guid.CreateVersion7(), "  Млинці   на молоці ", "mlyntsi-na-moloci");

    private static RecipeIngredientInput Item(Guid ingredientId, decimal? amount = 200, Guid? unitId = null, Guid? id = null)
        => new(id, ingredientId, amount, amount is null ? null : unitId ?? Gram, null, false, true);

    private static Recipe Publishable()
    {
        var recipe = NewDraft();
        recipe.SetIngredientGroups([new IngredientGroupInput(null, null, [Item(Flour)])]);
        recipe.SetSteps([new StepInput(null, "Змішати все.", null, null)]);
        return recipe;
    }

    [Fact]
    public void CreateDraft_NormalizesTitle_StartsAsDraftVersionOne()
    {
        var recipe = NewDraft();

        recipe.Title.ShouldBe("Млинці на молоці");
        recipe.Status.ShouldBe(RecipeStatus.Draft);
        recipe.Version.ShouldBe(1);
    }

    [Fact]
    public void Publish_WithoutIngredientsAndSteps_Throws()
    {
        var recipe = NewDraft();

        recipe.GetPublishProblems().Count.ShouldBe(2);
        Should.Throw<DomainException>(() => recipe.Publish(Now));
    }

    [Fact]
    public void Publish_Valid_SetsPublishedAt()
    {
        var recipe = Publishable();

        recipe.Publish(Now);

        recipe.Status.ShouldBe(RecipeStatus.Published);
        recipe.PublishedAt.ShouldBe(Now);
    }

    [Fact]
    public void MarkEdited_DraftKeepsVersion_PublishedIncrements()
    {
        var recipe = Publishable();
        recipe.MarkEdited();
        recipe.Version.ShouldBe(1); // правки чернетки версію не змінюють

        recipe.Publish(Now);
        recipe.MarkEdited();
        recipe.Version.ShouldBe(2);
    }

    [Fact]
    public void ChangeSlug_AfterPublish_Throws()
    {
        var recipe = Publishable();
        recipe.Publish(Now);

        Should.Throw<DomainException>(() => recipe.ChangeSlug("new-slug"));
    }

    [Fact]
    public void AmountWithoutUnit_Throws()
        => Should.Throw<DomainException>(() => NewDraft().SetIngredientGroups(
            [new IngredientGroupInput(null, null, [new RecipeIngredientInput(null, Flour, 100, null, null, false, false)])]));

    [Fact]
    public void ToTaste_NoAmountNoUnit_IsAllowed()
    {
        var recipe = NewDraft();
        recipe.SetIngredientGroups([new IngredientGroupInput(null, null, [Item(Flour, amount: null)])]);

        recipe.AllIngredients.Single().Amount.ShouldBeNull();
    }

    [Fact]
    public void SetIngredientGroups_KeepsIdsAndMovesBetweenGroups()
    {
        var recipe = NewDraft();
        recipe.SetIngredientGroups([new IngredientGroupInput(null, "Для тіста", [Item(Flour), Item(Egg, 2)])]);
        var group = recipe.IngredientGroups.Single();
        var eggRow = recipe.AllIngredients.Single(i => i.IngredientId == Egg);

        // яйце переїжджає в нову групу «Для крему», борошно лишається
        recipe.SetIngredientGroups(
        [
            new IngredientGroupInput(group.Id, "Для тіста", [Item(Flour, id: recipe.AllIngredients.Single(i => i.IngredientId == Flour).Id)]),
            new IngredientGroupInput(null, "Для крему", [Item(Egg, 3, id: eggRow.Id)]),
        ]);

        recipe.IngredientGroups.Count.ShouldBe(2);
        var moved = recipe.AllIngredients.Single(i => i.IngredientId == Egg);
        moved.Id.ShouldBe(eggRow.Id); // той самий рядок, а не новий
        moved.Amount.ShouldBe(3m);
        moved.GroupId.ShouldBe(recipe.IngredientGroups.Single(g => g.Title == "Для крему").Id);
    }

    [Fact]
    public void SetIngredientGroups_RemovesMissingRows()
    {
        var recipe = NewDraft();
        recipe.SetIngredientGroups([new IngredientGroupInput(null, null, [Item(Flour), Item(Egg, 2)])]);

        recipe.SetIngredientGroups([new IngredientGroupInput(null, null, [Item(Flour)])]);

        recipe.AllIngredients.Count().ShouldBe(1);
    }

    [Fact]
    public void SetSteps_OrdersByPosition_AndValidatesTimer()
    {
        var recipe = NewDraft();
        recipe.SetSteps([new StepInput(null, "Перший", null, 60), new StepInput(null, "Другий", null, null)]);

        recipe.Steps.Select(s => s.Order).ShouldBe(new[] { 0, 1 }, ignoreOrder: false);
        Should.Throw<DomainException>(() => recipe.SetSteps([new StepInput(null, "x", null, 0)]));
        Should.Throw<DomainException>(() => recipe.SetSteps([new StepInput(null, "   ", null, null)]));
    }

    [Fact]
    public void SetGallery_DistinctAndLimited()
    {
        var recipe = NewDraft();
        var photo = Guid.CreateVersion7();
        recipe.SetGallery([photo, photo]);
        recipe.Images.Count.ShouldBe(1);

        Should.Throw<DomainException>(() => recipe.SetGallery(Enumerable.Range(0, 11).Select(_ => Guid.CreateVersion7()).ToList()));
    }

    [Fact]
    public void ApplyDietLabels_CopiesFlags()
    {
        var recipe = NewDraft();
        recipe.ApplyDietLabels(new DietLabels(true, true, false, true, ["gluten"]));

        recipe.IsVegan.ShouldBeTrue();
        recipe.IsGlutenFree.ShouldBeFalse();
        recipe.AllergenSlugs.ShouldBe(new[] { "gluten" }, ignoreOrder: false);
    }

    [Fact]
    public void TotalMinutes_SumsPrepAndCook()
    {
        var recipe = NewDraft();
        recipe.UpdateDetails(new RecipeDetails("Борщ", null, null, null, null, Difficulty.Medium, 20, 90, 6, null));

        recipe.TotalMinutes.ShouldBe(110);
        recipe.Servings.ShouldBe(6);
    }
}
