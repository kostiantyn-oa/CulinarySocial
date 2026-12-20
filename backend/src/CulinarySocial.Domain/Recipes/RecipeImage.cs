namespace CulinarySocial.Domain.Recipes;

/// <summary>Фото галереї рецепта (обкладинка — окремо, CoverId).</summary>
public sealed class RecipeImage
{
    private RecipeImage() { } // для EF Core

    internal RecipeImage(Guid recipeId, Guid mediaId, int order)
    {
        RecipeId = recipeId;
        MediaId = mediaId;
        Order = order;
    }

    public Guid RecipeId { get; private set; }
    public Guid MediaId { get; private set; }
    public int Order { get; private set; }

    internal void SetOrder(int order) => Order = order;
}
