namespace CulinarySocial.Domain.Recipes;

/// <summary>
/// Активність рецепта за один день (за Києвом) — для графіків у Студії. Ключ — (RecipeId, Date).
/// Рядок є лише за дні, коли щось сталося. Пише його IRecipeStatsStore одним атомарним SQL-запитом.
/// </summary>
public sealed class RecipeDailyStats
{
    private RecipeDailyStats() { } // для EF Core

    public RecipeDailyStats(Guid recipeId, DateOnly date, int views, int likes, int saves)
    {
        RecipeId = recipeId;
        Date = date;
        Views = views;
        Likes = likes;
        Saves = saves;
    }

    public Guid RecipeId { get; private set; }
    public DateOnly Date { get; private set; }
    /// <summary>Один браузер — один перегляд на день; перегляди автора не рахуються</summary>
    public int Views { get; private set; }
    /// <summary>Лайки, поставлені цього дня</summary>
    public int Likes { get; private set; }
    /// <summary>Скільки людей зберегли рецепт цього дня</summary>
    public int Saves { get; private set; }
}
