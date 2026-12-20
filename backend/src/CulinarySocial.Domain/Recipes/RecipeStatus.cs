namespace CulinarySocial.Domain.Recipes;

public enum RecipeStatus
{
    Draft,
    Published,
    /// <summary>Приховано модератором (етап 10) — не видно в каталозі й за посиланням.</summary>
    Hidden,
}
