using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Текстовий пошук рецептів за назвою, описом та інгредієнтами, стійкий до одруківок.
/// У PostgreSQL — ILIKE і схожість триграм (pg_trgm), тому реалізація в Infrastructure.
/// </summary>
public interface IRecipeTextSearch
{
    /// <param name="ingredients">Довідник інгредієнтів — для пошуку рецептів, що містять «буряк», «бульбу»…</param>
    IQueryable<Recipe> Filter(IQueryable<Recipe> recipes, IQueryable<Ingredient> ingredients, string text);

    /// <summary>Спершу назви, що починаються з запиту, далі — за схожістю назви.</summary>
    IOrderedQueryable<Recipe> OrderByRelevance(IQueryable<Recipe> recipes, string text);
}
