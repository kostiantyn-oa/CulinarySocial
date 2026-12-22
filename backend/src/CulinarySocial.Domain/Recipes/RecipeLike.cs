namespace CulinarySocial.Domain.Recipes;

/// <summary>Лайк рецепта: «сподобалося», впливає на популярність. Ключ — (UserId, RecipeId).</summary>
public sealed class RecipeLike
{
    private RecipeLike() { } // для EF Core

    public RecipeLike(Guid userId, Guid recipeId, DateTimeOffset createdAt)
    {
        UserId = userId;
        RecipeId = recipeId;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public Guid RecipeId { get; private set; }
    /// <summary>Для «Популярного за 7 днів» рахуються лише свіжі лайки</summary>
    public DateTimeOffset CreatedAt { get; private set; }
}
