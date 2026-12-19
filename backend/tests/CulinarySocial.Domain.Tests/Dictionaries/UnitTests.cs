using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Dictionaries;
using Shouldly;

namespace CulinarySocial.Domain.Tests.Dictionaries;

public sealed class UnitTests
{
    private static readonly Unit Gram = new("грам", "г", UnitGroup.Mass, 1);
    private static readonly Unit Kilogram = new("кілограм", "кг", UnitGroup.Mass, 1000);
    private static readonly Unit Milliliter = new("мілілітр", "мл", UnitGroup.Volume, 1);
    private static readonly Unit Tablespoon = new("столова ложка", "ст. л.", UnitGroup.Volume, 15);
    private static readonly Unit Piece = new("штука", "шт.", UnitGroup.Piece, 1);
    private static readonly Unit Pinch = new("щіпка", "щіпка", UnitGroup.Other, 1);
    private static readonly Unit Bunch = new("пучок", "пуч.", UnitGroup.Other, 1);

    [Fact]
    public void Mass_Converts() => Kilogram.ConvertTo(0.5m, Gram).ShouldBe(500m);

    [Fact]
    public void Volume_Converts() => Tablespoon.ConvertTo(2m, Milliliter).ShouldBe(30m);

    [Fact]
    public void DifferentGroups_AreNotConvertible()
    {
        Tablespoon.IsConvertibleTo(Gram).ShouldBeFalse(); // «2 ст. л.» і «100 г» — окремі рядки
        Should.Throw<DomainException>(() => Tablespoon.ConvertTo(1m, Gram));
    }

    [Fact]
    public void OtherGroup_ConvertsOnlyToItself()
    {
        Pinch.IsConvertibleTo(Pinch).ShouldBeTrue();
        Pinch.IsConvertibleTo(Bunch).ShouldBeFalse(); // щіпка ≠ пучок, хоч група однакова
        Piece.IsConvertibleTo(Pinch).ShouldBeFalse();
    }

    [Fact]
    public void NonPositiveFactor_Throws()
        => Should.Throw<DomainException>(() => new Unit("x", "x", UnitGroup.Mass, 0));
}
