using CulinarySocial.Domain.Dictionaries;

namespace CulinarySocial.Domain.Recipes;

/// <param name="Amount">Округлена кількість (null — «за смаком»)</param>
/// <param name="UnitId">Одиниця результату (може змінитися: 1000 г → 1 кг)</param>
/// <param name="ExactAmount">Точне значення, якщо округлення помітне (лише для штук: «2 шт., точно 1,5»)</param>
public sealed record ScaledQuantity(decimal? Amount, Guid? UnitId, decimal? ExactAmount);

/// <summary>
/// Масштабування кількості на інше число порцій з «кухонним» округленням.
/// Одне джерело правди для рецептів і сетів меню (специфікація), покрите unit-тестами.
/// <list type="bullet">
/// <item>Маса й метричний об'єм (г/кг, мл/л): за величиною — 0,1 / 0,5 / 1 / 5; від 1000 — у кг/л з кроком 0,05.</item>
/// <item>Штуки: до цілого, щонайменше 1; точне значення — підказкою.</item>
/// <item>Ложки, склянки, щіпки, пучки: менше 1 — до чверті, далі — до половини.</item>
/// </list>
/// </summary>
public static class QuantityScaler
{
    private const decimal Kilo = 1000m;

    /// <param name="units">Усі одиниці довідника — щоб знайти кг/л для нормалізації.</param>
    public static ScaledQuantity Scale(decimal? amount, Unit? unit, decimal factor, IReadOnlyCollection<Unit> units)
    {
        if (amount is null || unit is null)
        {
            return new ScaledQuantity(null, unit?.Id, null);
        }
        if (factor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(factor), "Множник має бути додатним.");
        }

        var raw = amount.Value * factor;

        return unit.Group switch
        {
            UnitGroup.Piece => ScalePieces(raw, unit),
            UnitGroup.Mass or UnitGroup.Volume when unit.FactorToBase is 1m or Kilo => ScaleMetric(raw, unit, units),
            _ => new ScaledQuantity(RoundFraction(raw), unit.Id, null),
        };
    }

    /// <summary>Множник порцій: 4 → 6 порцій = 1,5.</summary>
    public static decimal Factor(int baseServings, int targetServings)
    {
        if (baseServings <= 0 || targetServings <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetServings), "Кількість порцій має бути додатною.");
        }
        return (decimal)targetServings / baseServings;
    }

    private static ScaledQuantity ScalePieces(decimal raw, Unit unit)
    {
        var rounded = Math.Max(1m, Math.Round(raw, MidpointRounding.AwayFromZero));
        var exact = Math.Round(raw, 2);
        return new ScaledQuantity(rounded, unit.Id, exact == rounded ? null : exact);
    }

    private static ScaledQuantity ScaleMetric(decimal raw, Unit unit, IReadOnlyCollection<Unit> units)
    {
        var baseAmount = raw * unit.FactorToBase; // у грамах або мілілітрах
        var baseUnit = units.FirstOrDefault(u => u.Group == unit.Group && u.FactorToBase == 1m);
        var kiloUnit = units.FirstOrDefault(u => u.Group == unit.Group && u.FactorToBase == Kilo);

        if (baseAmount >= Kilo && kiloUnit is not null)
        {
            return new ScaledQuantity(RoundTo(baseAmount / Kilo, 0.05m), kiloUnit.Id, null);
        }

        var target = baseUnit ?? unit;
        var step = baseAmount switch
        {
            < 1m => 0.1m,
            < 10m => 0.5m,
            < 100m => 1m,
            _ => 5m,
        };
        var value = RoundTo(baseAmount, step) / target.FactorToBase;
        return new ScaledQuantity(Math.Max(value, 0.1m), target.Id, null);
    }

    /// <summary>¼, ½, ¾ для малих кількостей ложок/склянок; далі — до половини.</summary>
    private static decimal RoundFraction(decimal raw)
        => raw < 1m ? Math.Max(0.25m, RoundTo(raw, 0.25m)) : RoundTo(raw, 0.5m);

    private static decimal RoundTo(decimal value, decimal step)
        => Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
}
