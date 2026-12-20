using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Recipes;

public sealed class QuantityScalerTests
{
    private static readonly Unit Gram = new("грам", "г", UnitGroup.Mass, 1);
    private static readonly Unit Kilogram = new("кілограм", "кг", UnitGroup.Mass, 1000);
    private static readonly Unit Milliliter = new("мілілітр", "мл", UnitGroup.Volume, 1);
    private static readonly Unit Liter = new("літр", "л", UnitGroup.Volume, 1000);
    private static readonly Unit Teaspoon = new("чайна ложка", "ч. л.", UnitGroup.Volume, 5);
    private static readonly Unit Tablespoon = new("столова ложка", "ст. л.", UnitGroup.Volume, 15);
    private static readonly Unit Piece = new("штука", "шт.", UnitGroup.Piece, 1);
    private static readonly Unit Pinch = new("щіпка", "щіпка", UnitGroup.Other, 1);
    private static readonly Unit[] Units = [Gram, Kilogram, Milliliter, Liter, Teaspoon, Tablespoon, Piece, Pinch];

    private static ScaledQuantity Scale(decimal amount, Unit unit, decimal factor)
        => QuantityScaler.Scale(amount, unit, factor, Units);

    [Fact]
    public void Eggs_OneAndHalf_RoundsUpToTwo_WithExactHint() // приклад зі специфікації
    {
        var result = Scale(1, Piece, 1.5m);

        result.Amount.ShouldBe(2m);
        result.UnitId.ShouldBe(Piece.Id);
        result.ExactAmount.ShouldBe(1.5m);
    }

    [Fact]
    public void Pieces_NeverBelowOne() => Scale(1, Piece, 0.25m).Amount.ShouldBe(1m);

    [Fact]
    public void Pieces_Whole_HasNoHint() => Scale(2, Piece, 2m).ExactAmount.ShouldBeNull();

    [Fact]
    public void Grams_ThousandBecomesKilogram() // приклад зі специфікації: 1000 г → 1 кг
    {
        var result = Scale(500, Gram, 2);

        result.Amount.ShouldBe(1m);
        result.UnitId.ShouldBe(Kilogram.Id);
    }

    [Fact]
    public void Kilograms_SmallBecomesGrams()
    {
        var result = Scale(0.5m, Kilogram, 0.5m);

        result.Amount.ShouldBe(250m);
        result.UnitId.ShouldBe(Gram.Id);
    }

    [Fact]
    public void Grams_ThirdOfSixHundred_Is335()
        => Scale(200, Gram, 5m / 3m).Amount.ShouldBe(335m);

    [Fact]
    public void Grams_SmallAmountsKeepHalves()
        => Scale(3, Gram, 1.5m).Amount.ShouldBe(4.5m);

    [Fact]
    public void Kilograms_RoundedToFiftyGrams()
        => Scale(1, Kilogram, 1.33m).Amount.ShouldBe(1.35m);

    [Fact]
    public void Milliliters_BecomeLiters() => Scale(750, Milliliter, 2).UnitId.ShouldBe(Liter.Id);

    [Fact]
    public void Spoons_KeepUnit_HalfSteps()
    {
        var result = Scale(2, Tablespoon, 1.6m); // 3,2 → 3

        result.Amount.ShouldBe(3m);
        result.UnitId.ShouldBe(Tablespoon.Id);
    }

    [Fact]
    public void Spoons_BelowOne_Quarters() => Scale(1, Teaspoon, 0.33m).Amount.ShouldBe(0.25m);

    [Fact]
    public void Pinch_Halves() => Scale(1, Pinch, 1.5m).Amount.ShouldBe(1.5m);

    [Fact]
    public void ToTaste_StaysNull()
    {
        var result = QuantityScaler.Scale(null, null, 2, Units);

        result.Amount.ShouldBeNull();
        result.UnitId.ShouldBeNull();
    }

    [Fact]
    public void Factor_FourToSix_IsOneAndHalf() => QuantityScaler.Factor(4, 6).ShouldBe(1.5m);
}
