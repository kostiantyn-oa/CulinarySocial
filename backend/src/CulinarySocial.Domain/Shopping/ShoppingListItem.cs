using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Shopping;

/// <summary>
/// Рядок списку покупок: інгредієнт довідника або власний текст — рівно одне з двох (CHECK у БД).
/// Amount — точна сума без округлення; для показу її округлює <see cref="ShoppingListMerger.Display"/>.
/// </summary>
public sealed class ShoppingListItem : AuditableEntity
{
    public const int CustomTextMaxLength = 200;

    private ShoppingListItem() { } // для EF Core

    private ShoppingListItem(Guid userId) => UserId = userId;

    public Guid UserId { get; private set; }
    public Guid? IngredientId { get; private set; }
    public string? CustomText { get; private set; }
    /// <summary>null — «за смаком» або власний пункт</summary>
    public decimal? Amount { get; private set; }
    public Guid? UnitId { get; private set; }
    /// <summary>Куплено</summary>
    public bool IsChecked { get; private set; }

    public static ShoppingListItem ForIngredient(Guid userId, Guid ingredientId, decimal? amount, Guid? unitId)
    {
        var item = new ShoppingListItem(userId) { IngredientId = ingredientId };
        if (amount is { } value && unitId is { } unit)
        {
            item.SetQuantity(value, unit);
        }
        return item;
    }

    public static ShoppingListItem Custom(Guid userId, string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length is 0 or > CustomTextMaxLength)
        {
            throw new DomainException($"Пункт списку — від 1 до {CustomTextMaxLength} символів.");
        }
        return new ShoppingListItem(userId) { CustomText = trimmed };
    }

    public void SetChecked(bool value) => IsChecked = value;

    /// <summary>Пропозицію інгредієнта об'єднано з наявним.</summary>
    public void ReplaceIngredient(Guid ingredientId) => IngredientId = ingredientId;

    internal void SetQuantity(decimal amount, Guid unitId)
    {
        if (amount <= 0)
        {
            throw new DomainException("Кількість має бути додатною.");
        }
        Amount = amount;
        UnitId = unitId;
    }
}
