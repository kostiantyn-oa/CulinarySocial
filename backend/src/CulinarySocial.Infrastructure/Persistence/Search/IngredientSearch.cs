using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Text;
using CulinarySocial.Domain.Dictionaries;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Infrastructure.Persistence.Search;

/// <summary>
/// PostgreSQL: ILIKE '%q%' по назві (прискорюється GIN-індексом gin_trgm_ops) і по масиву синонімів.
/// EF.Functions.ILike — розширення провайдера Npgsql, тому цей код саме тут, а не в Application.
/// </summary>
internal sealed class IngredientSearch : IIngredientSearch
{
    public IQueryable<Ingredient> FilterAndRank(IQueryable<Ingredient> query, string text)
    {
        var contains = LikePattern.Contains(text);
        var startsWith = LikePattern.StartsWith(text);
        const string escape = LikePattern.EscapeCharacter;

        return query
            .Where(i => EF.Functions.ILike(i.Name, contains, escape)
                || i.Synonyms.Any(s => EF.Functions.ILike(s, contains, escape)))
            .OrderByDescending(i => EF.Functions.ILike(i.Name, startsWith, escape))
            .ThenBy(i => i.Name.Length)
            .ThenBy(i => i.Name);
    }
}
