namespace CulinarySocial.Domain.Recipes;

public sealed class RecipeTag
{
    private RecipeTag() { } // для EF Core

    internal RecipeTag(Guid recipeId, Guid tagId)
    {
        RecipeId = recipeId;
        TagId = tagId;
    }

    public Guid RecipeId { get; private set; }
    public Guid TagId { get; private set; }
}
