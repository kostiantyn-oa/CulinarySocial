namespace CulinarySocial.Domain.Collections;

/// <summary>Рецепт у колекції. Ключ — (CollectionId, RecipeId): той самий рецепт може бути в кількох колекціях.</summary>
public sealed class CollectionRecipe
{
    private CollectionRecipe() { } // для EF Core

    public CollectionRecipe(Guid collectionId, Guid recipeId, DateTimeOffset addedAt)
    {
        CollectionId = collectionId;
        RecipeId = recipeId;
        AddedAt = addedAt;
    }

    public Guid CollectionId { get; private set; }
    public Guid RecipeId { get; private set; }
    /// <summary>Порядок у колекції й збереження за тиждень для «Популярного»</summary>
    public DateTimeOffset AddedAt { get; private set; }
}
