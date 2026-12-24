namespace CulinarySocial.Domain.Menus;

/// <summary>Загальний час сету чи секції — сума часу всіх страв (рішення: без паралельного готування).</summary>
/// <param name="Minutes">null — час не вказано в жодному рецепті</param>
/// <param name="IsPartial">Частина рецептів без часу: сума — «щонайменше стільки»</param>
public sealed record CookingTime(int? Minutes, bool IsPartial)
{
    public static CookingTime Sum(IEnumerable<int?> recipeMinutes)
    {
        var all = recipeMinutes.ToList();
        var known = all.OfType<int>().ToList();
        return known.Count == 0 ? new CookingTime(null, false) : new CookingTime(known.Sum(), known.Count < all.Count);
    }
}
