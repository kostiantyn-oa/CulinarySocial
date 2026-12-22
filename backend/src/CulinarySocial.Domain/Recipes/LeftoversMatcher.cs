namespace CulinarySocial.Domain.Recipes;

/// <param name="IsBasic">Базовий продукт довідника: сіль, олія, вода, цукор</param>
public sealed record LeftoversIngredient(Guid IngredientId, bool IsMain, bool IsOptional, bool IsBasic);

/// <param name="Required">Скільки продуктів потрібно для страви</param>
/// <param name="Missing">Яких із них немає</param>
public sealed record LeftoversMatch(int Required, IReadOnlyList<Guid> Missing)
{
    public int Matched => Required - Missing.Count;
}

/// <summary>
/// Пошук за залишками (специфікація) — детермінований алгоритм без ШІ: чи вистачає людині
/// основних інгредієнтів рецепта.
/// <list type="bullet">
/// <item>необов'язкові інгредієнти не враховуються;</item>
/// <item>базові продукти не враховуються, якщо користувач їх має; якщо ні — потрібні всі, що є в рецепті;</item>
/// <item>якщо автор не позначив жодного основного, основними вважаються всі обов'язкові —
/// інакше такий рецепт ніколи б не знайшовся.</item>
/// </list>
/// </summary>
public static class LeftoversMatcher
{
    /// <summary>«Не вистачає 1–2 інгредієнтів»</summary>
    public const int MaxMissing = 2;

    /// <returns>null — рецепт не підходить: бракує понад двох або не збіглося нічого</returns>
    public static LeftoversMatch? Match(
        IEnumerable<LeftoversIngredient> ingredients, IReadOnlySet<Guid> available, bool hasBasics)
    {
        // Той самий продукт може бути в кількох групах («Для тіста», «Для крему»)
        var products = ingredients
            .Where(i => !i.IsOptional)
            .GroupBy(i => i.IngredientId)
            .Select(g => new { Id = g.Key, IsMain = g.Any(i => i.IsMain), g.First().IsBasic })
            .ToList();

        var regular = products.Where(p => !p.IsBasic).ToList();
        var main = regular.Any(p => p.IsMain) ? regular.Where(p => p.IsMain).ToList() : regular;
        if (!main.Any(p => available.Contains(p.Id)))
        {
            return null; // самих лише базових продуктів для збігу замало
        }

        var required = hasBasics ? main : [.. main, .. products.Where(p => p.IsBasic)];
        var missing = required.Where(p => !available.Contains(p.Id)).Select(p => p.Id).ToList();
        return missing.Count > MaxMissing ? null : new LeftoversMatch(required.Count, missing);
    }
}
