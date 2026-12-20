using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Recipes;

/// <summary>Крок приготування: текст, необов'язкове фото і таймер.</summary>
public sealed class RecipeStep : Entity
{
    private RecipeStep() { } // для EF Core

    internal RecipeStep(Guid recipeId, StepInput input, int order)
    {
        RecipeId = recipeId;
        Update(input, order);
    }

    public Guid RecipeId { get; private set; }
    public int Order { get; private set; }
    public string Text { get; private set; } = null!;
    public Guid? ImageId { get; private set; }
    public int? TimerSeconds { get; private set; }

    internal void Update(StepInput input, int order)
    {
        var text = input.Text?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            throw new DomainException($"Крок {order + 1}: опишіть, що робити.");
        }
        if (text.Length > RecipeConstraints.StepTextMaxLength)
        {
            throw new DomainException($"Крок {order + 1}: не більше {RecipeConstraints.StepTextMaxLength} символів.");
        }
        if (input.TimerSeconds is { } timer && (timer <= 0 || timer > RecipeConstraints.MaxTimerSeconds))
        {
            throw new DomainException($"Крок {order + 1}: таймер — від 1 секунди до 24 годин.");
        }

        Text = text;
        ImageId = input.ImageId;
        TimerSeconds = input.TimerSeconds;
        Order = order;
    }
}
