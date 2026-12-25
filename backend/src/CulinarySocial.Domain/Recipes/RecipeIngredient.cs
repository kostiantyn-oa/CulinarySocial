using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Recipes;

/// <summary>Інгредієнт у рецепті: посилання на довідник + кількість і одиниця (або «за смаком»).</summary>
public sealed class RecipeIngredient : Entity
{
    private RecipeIngredient() { } // для EF Core

    internal RecipeIngredient(Guid groupId, RecipeIngredientInput input, int order)
    {
        GroupId = groupId;
        Update(input, order);
    }

    public Guid GroupId { get; private set; }
    public Guid IngredientId { get; private set; }
    /// <summary>null — «за смаком».</summary>
    public decimal? Amount { get; private set; }
    public Guid? UnitId { get; private set; }
    public string? Note { get; private set; }
    public bool IsOptional { get; private set; }
    /// <summary>Основний інгредієнт — враховується в пошуку за залишками.</summary>
    public bool IsMain { get; private set; }
    public int Order { get; private set; }

    internal void MoveTo(Guid groupId) => GroupId = groupId;

    internal void ReplaceIngredient(Guid ingredientId) => IngredientId = ingredientId;

    internal void Update(RecipeIngredientInput input, int order)
    {
        if (input.Amount is { } amount && (amount <= 0 || amount > RecipeConstraints.MaxAmount))
        {
            throw new DomainException("Кількість має бути додатною.");
        }
        if (input.Amount is not null && input.UnitId is null)
        {
            throw new DomainException("Для кількості потрібна одиниця виміру.");
        }
        if (input.Amount is null && input.UnitId is not null)
        {
            throw new DomainException("Одиниця без кількості: залиште кількість порожньою лише для «за смаком».");
        }

        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        if (note?.Length > RecipeConstraints.NoteMaxLength)
        {
            throw new DomainException($"Примітка — не більше {RecipeConstraints.NoteMaxLength} символів.");
        }

        IngredientId = input.IngredientId;
        Amount = input.Amount;
        UnitId = input.UnitId;
        Note = note;
        IsOptional = input.IsOptional;
        IsMain = input.IsMain;
        Order = order;
    }
}
