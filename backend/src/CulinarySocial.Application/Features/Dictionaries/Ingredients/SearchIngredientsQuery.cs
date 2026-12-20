using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Dictionaries;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Dictionaries.Ingredients;

/// <summary>
/// Автодоповнення інгредієнтів для редактора рецепта і пошуку за залишками.
/// З Ids — повертає саме ці інгредієнти: каталог показує назви фільтрів «містить / не містить» з URL.
/// </summary>
public sealed record SearchIngredientsQuery(
    string? Q, int Limit = SearchIngredientsQuery.DefaultLimit, IReadOnlyList<Guid>? Ids = null)
    : IRequest<IReadOnlyList<IngredientDto>>
{
    public const int DefaultLimit = 10;
    public const int MaxLimit = 30;
}

/// <summary>
/// Шукає за назвою та синонімами через IIngredientSearch (у PostgreSQL — ILIKE з індексом pg_trgm).
/// Спершу — назви, що починаються з запиту, далі коротші. Видно затверджені інгредієнти
/// і власні пропозиції користувача на модерації — їх автор може одразу додати в рецепт.
/// </summary>
internal sealed class SearchIngredientsQueryHandler(
    IApplicationDbContext db, ICurrentUser currentUser, IIngredientSearch ingredientSearch)
    : IRequestHandler<SearchIngredientsQuery, IReadOnlyList<IngredientDto>>
{
    public async Task<IReadOnlyList<IngredientDto>> Handle(SearchIngredientsQuery request, CancellationToken cancellationToken)
    {
        var limit = Math.Clamp(request.Limit, 1, SearchIngredientsQuery.MaxLimit);
        var q = request.Q?.Trim() ?? string.Empty;
        var userId = currentUser.UserId;

        var query = db.Ingredients.AsNoTracking().Where(i =>
            i.Status == IngredientStatus.Approved
            || (i.Status == IngredientStatus.Pending && userId != null && i.SuggestedByUserId == userId));

        if (request.Ids is { Count: > 0 })
        {
            var ids = request.Ids.Distinct().Take(SearchIngredientsQuery.MaxLimit).ToList();
            query = query.Where(i => ids.Contains(i.Id)).OrderBy(i => i.Name);
            limit = ids.Count;
            q = string.Empty;
        }
        else if (q.Length == 0)
        {
            query = query.OrderBy(i => i.Name);
        }
        else
        {
            query = ingredientSearch.FilterAndRank(query, q);
        }

        var rows = await query
            .Take(limit)
            .Select(i => new
            {
                i.Id, i.Name, i.CategoryId, i.IsVegan, i.IsVegetarian, i.IsBasic, i.Status, i.Synonyms,
                Allergens = i.Allergens.OrderBy(a => a.SortOrder).Select(a => a.Slug).ToList(),
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new IngredientDto(
                r.Id, r.Name, r.CategoryId, r.IsVegan, r.IsVegetarian, r.IsBasic, r.Status, r.Allergens,
                MatchedSynonym: FindMatchedSynonym(r.Name, r.Synonyms, q)))
            .ToList();
    }

    /// <summary>Синонім показуємо лише тоді, коли сама назва запиту не містить: «бульба» → «Картопля (бульба)».</summary>
    private static string? FindMatchedSynonym(string name, List<string> synonyms, string q)
        => q.Length == 0 || name.Contains(q, StringComparison.OrdinalIgnoreCase)
            ? null
            : synonyms.FirstOrDefault(s => s.Contains(q, StringComparison.OrdinalIgnoreCase));
}
