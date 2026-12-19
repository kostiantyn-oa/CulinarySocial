using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Dictionaries;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Dictionaries.GetDictionary;

public sealed record DictionaryItemDto(Guid Id, string Name, string Slug);

/// <param name="FactorToBase">Множник до базової одиниці групи (г або мл)</param>
public sealed record UnitDto(Guid Id, string Name, string Abbreviation, UnitGroup Group, decimal FactorToBase);

/// <summary>
/// Простий довідник за типом: units, allergens, categories, cuisines, tags, ingredient-categories.
/// Повертає object, бо одиниці мають інші поля; контролер серіалізує як є.
/// </summary>
public sealed record GetDictionaryQuery(string Type) : IRequest<object>
{
    public static readonly IReadOnlyList<string> SupportedTypes =
        ["units", "allergens", "categories", "cuisines", "tags", "ingredient-categories"];
}

internal sealed class GetDictionaryQueryHandler(IApplicationDbContext db) : IRequestHandler<GetDictionaryQuery, object>
{
    public async Task<object> Handle(GetDictionaryQuery request, CancellationToken cancellationToken)
        => request.Type.ToLowerInvariant() switch
        {
            "units" => await db.Units.AsNoTracking()
                .OrderBy(u => u.SortOrder)
                .Select(u => new UnitDto(u.Id, u.Name, u.Abbreviation, u.Group, u.FactorToBase))
                .ToListAsync(cancellationToken),
            "allergens" => await ListAsync(db.Allergens, cancellationToken),
            "categories" => await ListAsync(db.Categories, cancellationToken),
            "cuisines" => await ListAsync(db.Cuisines, cancellationToken),
            "tags" => await ListAsync(db.Tags, cancellationToken),
            "ingredient-categories" => await ListAsync(db.IngredientCategories, cancellationToken),
            _ => throw new NotFoundException(
                $"Довідника «{request.Type}» немає. Доступні: {string.Join(", ", GetDictionaryQuery.SupportedTypes)}."),
        };

    private static async Task<List<DictionaryItemDto>> ListAsync<T>(DbSet<T> set, CancellationToken cancellationToken)
        where T : DictionaryItem
        => await set.AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .Select(x => new DictionaryItemDto(x.Id, x.Name, x.Slug))
            .ToListAsync(cancellationToken);
}
