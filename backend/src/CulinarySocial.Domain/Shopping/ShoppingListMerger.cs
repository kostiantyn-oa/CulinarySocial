using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Domain.Shopping;

/// <param name="Amount">null — «за смаком»</param>
public sealed record ShoppingNeed(Guid IngredientId, decimal? Amount, Guid? UnitId);

/// <summary>
/// Підсумовування списку покупок (специфікація) — детерміновано, без ШІ:
/// <list type="bullet">
/// <item>та сама одиниця — просто сума: 2 ст. л. + 1 ст. л. = 3 ст. л.;</item>
/// <item>різні одиниці однієї групи — у грами або мілілітри: 200 г + 0,5 кг = 700 г, 2 ст. л. + 100 мл = 130 мл;</item>
/// <item>різні групи («2 ст. л.» та «100 г») — окремими рядками;</item>
/// <item>«за смаком» не додає рядка, якщо інгредієнт уже є в списку.</item>
/// </list>
/// Сума зберігається точною, округлення — один раз, при показі: інакше похибки накопичувалися б.
/// </summary>
public static class ShoppingListMerger
{
    /// <param name="current">Ще не куплені рядки: до позначених «куплено» нічого не додаємо</param>
    /// <returns>Нові рядки; наявні змінюються на місці</returns>
    public static IReadOnlyList<ShoppingListItem> Add(
        Guid userId, IEnumerable<ShoppingListItem> current, IEnumerable<ShoppingNeed> needs, IReadOnlyCollection<Unit> units)
    {
        var unitsById = units.ToDictionary(u => u.Id);
        var open = current.Where(i => !i.IsChecked && i.IngredientId is not null).ToList();
        var added = new List<ShoppingListItem>();

        foreach (var need in needs)
        {
            var rows = open.Where(i => i.IngredientId == need.IngredientId).ToList();
            var unit = need.UnitId is { } unitId ? unitsById.GetValueOrDefault(unitId) : null;

            if (need.Amount is not { } amount || unit is null)
            {
                if (rows.Count == 0)
                {
                    AddRow(null, null);
                }
                continue;
            }

            if (rows.Find(r => r.UnitId == unit.Id) is { } same)
            {
                same.SetQuantity(same.Amount!.Value + amount, unit.Id);
            }
            else if (rows.Find(r => UnitOf(r)?.IsConvertibleTo(unit) == true) is { } convertible)
            {
                var rowUnit = UnitOf(convertible)!;
                var target = units.FirstOrDefault(u => u.Group == unit.Group && u.FactorToBase == 1m) ?? rowUnit;
                convertible.SetQuantity(rowUnit.ConvertTo(convertible.Amount!.Value, target) + unit.ConvertTo(amount, target), target.Id);
            }
            else if (rows.Find(r => r.Amount is null) is { } toTaste)
            {
                toTaste.SetQuantity(amount, unit.Id); // було «за смаком» — тепер відомо скільки
            }
            else
            {
                AddRow(amount, unit.Id);
            }

            void AddRow(decimal? value, Guid? id)
            {
                var row = ShoppingListItem.ForIngredient(userId, need.IngredientId, value, id);
                open.Add(row);
                added.Add(row);
            }
        }

        return added;

        Unit? UnitOf(ShoppingListItem item) => item.UnitId is { } id ? unitsById.GetValueOrDefault(id) : null;
    }

    /// <summary>
    /// Кількість для показу: ті самі правила округлення, що й на сторінці рецепта (1200 г → 1,2 кг),
    /// але штуки — завжди вгору: для 2,2 яйця треба купити 3.
    /// </summary>
    public static ScaledQuantity Display(decimal? amount, Unit? unit, IReadOnlyCollection<Unit> units)
    {
        if (amount is { } value && unit?.Group == UnitGroup.Piece)
        {
            // до сотих — бо 0,667 × 3 = 2,001, а це не привід купувати третє яйце
            return new ScaledQuantity(Math.Max(1m, Math.Ceiling(Math.Round(value, 2))), unit.Id, null);
        }
        return QuantityScaler.Scale(amount, unit, 1m, units);
    }
}
