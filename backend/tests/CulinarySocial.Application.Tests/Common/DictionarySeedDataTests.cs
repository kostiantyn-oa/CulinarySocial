using CulinarySocial.Application.Common.Seeding;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Dictionaries;
using Shouldly;

namespace CulinarySocial.Application.Tests.Common;

/// <summary>Перевіряє цілісність початкових даних ще до запуску на базі.</summary>
public sealed class DictionarySeedDataTests
{
    [Fact]
    public void Ingredients_HaveUniqueNormalizedNames()
    {
        var names = DictionarySeedData.Ingredients.Select(i => Ingredient.NormalizeName(i.Name)).ToList();
        names.Count.ShouldBe(names.Distinct().Count());
    }

    [Fact]
    public void Ingredients_ReferenceExistingCategories()
    {
        var categories = DictionarySeedData.IngredientCategories.Select(c => c.Name).ToHashSet();
        DictionarySeedData.Ingredients.Where(i => !categories.Contains(i.Category)).Select(i => i.Name).ShouldBeEmpty();
    }

    [Fact]
    public void Ingredients_ReferenceExistingAllergens()
    {
        var codes = DictionarySeedData.Allergens.Select(a => a.Slug!).ToHashSet();
        DictionarySeedData.Ingredients
            .SelectMany(i => i.Allergens.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(code => !codes.Contains(code))
            .ShouldBeEmpty();
    }

    [Fact]
    public void BasicProducts_MatchSpecification()
        => DictionarySeedData.Ingredients.Where(i => i.IsBasic).Select(i => i.Name).Order()
            .ShouldBe(new[] { "Вода", "Олія соняшникова", "Перець чорний мелений", "Сіль", "Цукор" });

    [Fact]
    public void Allergens_AreTheFourteenEuAllergensWithUniqueCodes()
    {
        DictionarySeedData.Allergens.Count.ShouldBe(14);
        DictionarySeedData.Allergens.Select(a => a.Slug).Distinct().Count().ShouldBe(14);
    }

    [Fact]
    public void DictionaryNames_ProduceUniqueSlugs()
    {
        foreach (var list in new[] { DictionarySeedData.IngredientCategories, DictionarySeedData.Categories, DictionarySeedData.Cuisines, DictionarySeedData.Tags })
        {
            var slugs = list.Select(d => d.Slug ?? Transliteration.Slugify(d.Name)).ToList();
            slugs.ShouldAllBe(s => s.Length > 0);
            slugs.Count.ShouldBe(slugs.Distinct().Count());
        }
    }

    [Fact]
    public void Units_HaveValidGroupsAndUniqueNames()
    {
        DictionarySeedData.Units.ShouldAllBe(u => Enum.IsDefined(Enum.Parse<UnitGroup>(u.Group)) && u.FactorToBase > 0);
        DictionarySeedData.Units.Select(u => u.Name).Distinct().Count().ShouldBe(DictionarySeedData.Units.Count);
    }

    [Fact]
    public void Synonyms_DoNotDuplicateOtherIngredientNames()
    {
        // синонім, що збігається з назвою іншого інгредієнта, плутав би автодоповнення
        var names = DictionarySeedData.Ingredients.Select(i => i.Name.ToLowerInvariant()).ToHashSet();
        DictionarySeedData.Ingredients
            .SelectMany(i => i.Synonyms.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(s => names.Contains(s.ToLowerInvariant()) && !s.Equals(i.Name, StringComparison.OrdinalIgnoreCase))
                .Select(s => $"{i.Name} → {s}"))
            .ShouldBeEmpty();
    }
}
