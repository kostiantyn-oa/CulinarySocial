using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Shopping;

/// <summary>З яких рецептів складено список: «Млинці — 6 порцій». Ключ — (UserId, RecipeId).</summary>
public sealed class ShoppingListSource
{
    private ShoppingListSource() { } // для EF Core

    public ShoppingListSource(Guid userId, Guid recipeId, int servings)
    {
        UserId = userId;
        RecipeId = recipeId;
        AddServings(servings);
    }

    public Guid UserId { get; private set; }
    public Guid RecipeId { get; private set; }
    public int Servings { get; private set; }

    /// <summary>Рецепт додали ще раз — порції сумуються, як і кількості.</summary>
    public void AddServings(int servings)
    {
        if (servings <= 0)
        {
            throw new DomainException("Кількість порцій має бути додатною.");
        }
        Servings += servings;
    }
}
