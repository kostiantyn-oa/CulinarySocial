using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Dictionaries;

/// <summary>
/// Одиниця виміру. FactorToBase — множник до базової одиниці групи:
/// маса → грам (кг = 1000), об'єм → мілілітр (л = 1000, ст. л. = 15, ч. л. = 5).
/// </summary>
public sealed class Unit : Entity
{
    private Unit() { } // для EF Core

    public Unit(string name, string abbreviation, UnitGroup group, decimal factorToBase, int sortOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(abbreviation))
        {
            throw new DomainException("Назва та скорочення одиниці обов'язкові.");
        }
        if (factorToBase <= 0)
        {
            throw new DomainException("Множник до базової одиниці має бути додатним.");
        }

        Name = name.Trim();
        Abbreviation = abbreviation.Trim();
        Group = group;
        FactorToBase = factorToBase;
        SortOrder = sortOrder;
    }

    public string Name { get; private set; } = null!;
    public string Abbreviation { get; private set; } = null!;
    public UnitGroup Group { get; private set; }
    public decimal FactorToBase { get; private set; }
    public int SortOrder { get; private set; }

    /// <summary>Чи можна перерахувати кількість з цієї одиниці в іншу.</summary>
    public bool IsConvertibleTo(Unit other)
        => Id == other.Id || (Group == other.Group && Group is UnitGroup.Mass or UnitGroup.Volume);

    /// <summary>Перерахунок кількості: 0,5 кг → 500 г.</summary>
    public decimal ConvertTo(decimal amount, Unit target)
    {
        if (!IsConvertibleTo(target))
        {
            throw new DomainException($"Не можна перерахувати «{Abbreviation}» у «{target.Abbreviation}».");
        }

        return Id == target.Id ? amount : amount * FactorToBase / target.FactorToBase;
    }
}
