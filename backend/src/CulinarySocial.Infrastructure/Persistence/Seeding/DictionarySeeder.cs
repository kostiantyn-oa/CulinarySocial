using CulinarySocial.Application.Common.Seeding;
using CulinarySocial.Domain.Dictionaries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CulinarySocial.Infrastructure.Persistence.Seeding;

/// <summary>
/// Заповнює порожні довідники початковими даними. Непорожній довідник не чіпає: далі його веде адміністратор,
/// і видалений чи перейменований ним запис не має з'являтися знову після перезапуску.
/// </summary>
public sealed class DictionarySeeder(AppDbContext db, ILogger<DictionarySeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var added = 0;
        added += await SeedItemsAsync(db.IngredientCategories, DictionarySeedData.IngredientCategories, (n, s, o) => new IngredientCategory(n, s, o), cancellationToken);
        added += await SeedItemsAsync(db.Allergens, DictionarySeedData.Allergens, (n, s, o) => new Allergen(n, s!, o), cancellationToken);
        added += await SeedItemsAsync(db.Categories, DictionarySeedData.Categories, (n, s, o) => new Category(n, s, o), cancellationToken);
        added += await SeedItemsAsync(db.Cuisines, DictionarySeedData.Cuisines, (n, s, o) => new Cuisine(n, s, o), cancellationToken);
        added += await SeedItemsAsync(db.Tags, DictionarySeedData.Tags, (n, s, o) => new Tag(n, s, o), cancellationToken);
        added += await SeedUnitsAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken); // інгредієнти посилаються на категорії та алергени

        added += await SeedIngredientsAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        if (added > 0)
        {
            logger.LogInformation("Довідники: додано {Count} записів початкових даних.", added);
        }
    }

    private static async Task<int> SeedItemsAsync<T>(
        DbSet<T> set,
        IReadOnlyList<DictionarySeed> seeds,
        Func<string, string?, int, T> create,
        CancellationToken cancellationToken)
        where T : DictionaryItem
    {
        if (await set.AnyAsync(cancellationToken))
        {
            return 0;
        }
        var existingSlugs = new HashSet<string>();
        var added = 0;

        for (var i = 0; i < seeds.Count; i++)
        {
            var item = create(seeds[i].Name, seeds[i].Slug, (i + 1) * 10); // крок 10 — місце для вставок між
            if (existingSlugs.Add(item.Slug))
            {
                set.Add(item);
                added++;
            }
        }

        return added;
    }

    private async Task<int> SeedUnitsAsync(CancellationToken cancellationToken)
    {
        if (await db.Units.AnyAsync(cancellationToken))
        {
            return 0;
        }
        var existing = new HashSet<string>();
        var added = 0;

        for (var i = 0; i < DictionarySeedData.Units.Count; i++)
        {
            var seed = DictionarySeedData.Units[i];
            if (existing.Add(seed.Name))
            {
                db.Units.Add(new Unit(seed.Name, seed.Abbreviation, Enum.Parse<UnitGroup>(seed.Group), seed.FactorToBase, (i + 1) * 10));
                added++;
            }
        }

        return added;
    }

    private async Task<int> SeedIngredientsAsync(CancellationToken cancellationToken)
    {
        if (await db.Ingredients.AnyAsync(cancellationToken))
        {
            return 0;
        }
        var existing = new HashSet<string>();
        var categories = await db.IngredientCategories.ToDictionaryAsync(c => c.Name, cancellationToken);
        var allergens = await db.Allergens.ToDictionaryAsync(a => a.Slug, cancellationToken);
        var added = 0;

        foreach (var seed in DictionarySeedData.Ingredients)
        {
            var name = Ingredient.NormalizeName(seed.Name);
            if (!existing.Add(name) || !categories.TryGetValue(seed.Category, out var category))
            {
                continue;
            }

            var ingredient = Ingredient.Create(
                name,
                category.Id,
                isVegan: seed.Diet == SeedDiet.Vegan,
                isVegetarian: seed.Diet != SeedDiet.Animal,
                isBasic: seed.IsBasic);
            ingredient.SetSynonyms(Split(seed.Synonyms, ','));
            ingredient.SetAllergens(Split(seed.Allergens, ' ').Select(code => allergens[code]));

            db.Ingredients.Add(ingredient);
            added++;
        }

        return added;
    }

    private static IEnumerable<string> Split(string value, char separator)
        => value.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
