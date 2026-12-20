using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Recipes;

/// <summary>Група інгредієнтів за призначенням: «Для тіста», «Для крему». Без назви — просто список.</summary>
public sealed class RecipeIngredientGroup : Entity
{
    internal readonly List<RecipeIngredient> Items = [];

    private RecipeIngredientGroup() { } // для EF Core

    internal RecipeIngredientGroup(Guid recipeId, string? title, int order)
    {
        RecipeId = recipeId;
        Update(title, order);
    }

    public Guid RecipeId { get; private set; }
    public string? Title { get; private set; }
    public int Order { get; private set; }

    public IReadOnlyCollection<RecipeIngredient> Ingredients => Items.AsReadOnly();

    internal void Update(string? title, int order)
    {
        var trimmed = string.IsNullOrWhiteSpace(title) ? null : title.Trim();
        if (trimmed?.Length > RecipeConstraints.GroupTitleMaxLength)
        {
            throw new DomainException($"Назва групи — не більше {RecipeConstraints.GroupTitleMaxLength} символів.");
        }

        Title = trimmed;
        Order = order;
    }
}
