using CulinarySocial.Domain.Dictionaries;

namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Текстовий пошук інгредієнтів. Реалізація залежить від СУБД (у PostgreSQL — ILIKE з GIN-індексом pg_trgm),
/// тому живе в Infrastructure: Application не посилається на провайдера бази даних.
/// </summary>
public interface IIngredientSearch
{
    /// <summary>
    /// Залишає інгредієнти, у назві або синонімах яких є підрядок (без урахування регістру),
    /// і впорядковує: спершу назви, що починаються з запиту, далі коротші, далі за алфавітом.
    /// </summary>
    IQueryable<Ingredient> FilterAndRank(IQueryable<Ingredient> query, string text);
}
