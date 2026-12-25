namespace CulinarySocial.Domain.Recipes;

public enum RecipeStatus
{
    Draft,
    Published,
    /// <summary>Приховано модерацією — не видно в каталозі й за посиланням.</summary>
    Hidden,
}
