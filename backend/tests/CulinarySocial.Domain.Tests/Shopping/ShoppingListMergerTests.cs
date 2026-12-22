using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Shopping;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Shopping;

public sealed class ShoppingListMergerTests
{
    private static readonly Unit Gram = new("грам", "г", UnitGroup.Mass, 1);
    private static readonly Unit Kilogram = new("кілограм", "кг", UnitGroup.Mass, 1000);
    private static readonly Unit Milliliter = new("мілілітр", "мл", UnitGroup.Volume, 1);
    private static readonly Unit Liter = new("літр", "л", UnitGroup.Volume, 1000);
    private static readonly Unit Tablespoon = new("столова ложка", "ст. л.", UnitGroup.Volume, 15);
    private static readonly Unit Piece = new("штука", "шт.", UnitGroup.Piece, 1);
    private static readonly Unit Clove = new("зубчик", "зуб.", UnitGroup.Other, 1);
    private static readonly Unit Bunch = new("пучок", "пуч.", UnitGroup.Other, 1);
    private static readonly Unit[] Units = [Gram, Kilogram, Milliliter, Liter, Tablespoon, Piece, Clove, Bunch];

    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly Guid Flour = Guid.CreateVersion7();

    /// <summary>Послідовно додає потреби в порожній список і повертає всі рядки.</summary>
    private static List<ShoppingListItem> Merge(params (decimal? Amount, Unit? Unit)[] needs)
    {
        var list = new List<ShoppingListItem>();
        foreach (var (amount, unit) in needs)
        {
            list.AddRange(ShoppingListMerger.Add(UserId, list, [new ShoppingNeed(Flour, amount, unit?.Id)], Units));
        }
        return list;
    }

    [Fact]
    public void GramsPlusKilograms_GivesGrams() // приклад зі специфікації
    {
        var row = Merge((200, Gram), (0.5m, Kilogram)).ShouldHaveSingleItem();
        row.Amount.ShouldBe(700m);
        row.UnitId.ShouldBe(Gram.Id);
    }

    [Fact]
    public void SameUnit_StaysAsIs()
    {
        var row = Merge((2, Tablespoon), (1, Tablespoon)).ShouldHaveSingleItem();
        row.Amount.ShouldBe(3m);
        row.UnitId.ShouldBe(Tablespoon.Id);
    }

    [Fact]
    public void SpoonsPlusMilliliters_GivesMilliliters()
    {
        var row = Merge((2, Tablespoon), (100, Milliliter)).ShouldHaveSingleItem();
        row.Amount.ShouldBe(130m);
        row.UnitId.ShouldBe(Milliliter.Id);
    }

    [Fact]
    public void DifferentGroups_AreSeparateRows() // приклад зі специфікації: «2 ст. л.» та «100 г»
        => Merge((2, Tablespoon), (100, Gram)).Count.ShouldBe(2);

    [Fact]
    public void OtherUnits_AreNotConverted() => Merge((2, Clove), (1, Bunch)).Count.ShouldBe(2);

    [Fact]
    public void ToTaste_DoesNotDuplicateExistingRow() => Merge((5, Gram), (null, null)).ShouldHaveSingleItem().Amount.ShouldBe(5m);

    [Fact]
    public void ToTaste_BecomesQuantity_WhenAmountIsKnown() => Merge((null, null), (5, Gram)).ShouldHaveSingleItem().Amount.ShouldBe(5m);

    [Fact]
    public void CheckedRow_IsNotChanged()
    {
        var bought = ShoppingListItem.ForIngredient(UserId, Flour, 200, Gram.Id);
        bought.SetChecked(true);

        var added = ShoppingListMerger.Add(UserId, [bought], [new ShoppingNeed(Flour, 100, Gram.Id)], Units);

        bought.Amount.ShouldBe(200m);
        added.ShouldHaveSingleItem().Amount.ShouldBe(100m);
    }

    [Fact]
    public void SameIngredientTwiceInOneRecipe_IsSummed()
        => ShoppingListMerger.Add(UserId, [], [new ShoppingNeed(Flour, 100, Gram.Id), new ShoppingNeed(Flour, 50, Gram.Id)], Units)
            .ShouldHaveSingleItem().Amount.ShouldBe(150m);

    [Fact]
    public void Display_LargeMass_InKilograms()
    {
        var shown = ShoppingListMerger.Display(1200, Gram, Units);
        shown.Amount.ShouldBe(1.2m);
        shown.UnitId.ShouldBe(Kilogram.Id);
    }

    [Theory]
    [InlineData(2.2, 3)]
    [InlineData(2.001, 2)]
    [InlineData(0.3, 1)]
    public void Display_Pieces_RoundUp(double amount, int expected)
        => ShoppingListMerger.Display((decimal)amount, Piece, Units).Amount.ShouldBe((decimal)expected);

    [Fact]
    public void Custom_EmptyText_Throws() => Should.Throw<DomainException>(() => ShoppingListItem.Custom(UserId, "  "));

    [Fact]
    public void Source_SumsServings()
    {
        var source = new ShoppingListSource(UserId, Flour, 4);
        source.AddServings(2);
        source.Servings.ShouldBe(6);
    }
}
