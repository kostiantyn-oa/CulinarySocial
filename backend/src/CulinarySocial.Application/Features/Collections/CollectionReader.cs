using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Collections;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Collections;

/// <summary>Спільне для колекцій: доступ, «Збережене» за замовчуванням, перетворення на DTO.</summary>
internal sealed class CollectionReader(IApplicationDbContext db, RecipeCardLoader loader)
{
    /// <summary>
    /// «Збережене» створюється при першому зверненні — тож воно є і в тих, хто зареєструвався до етапу 6.
    /// Якщо два запити прийшли одночасно, другий упреться в унікальний індекс і візьме вже створену.
    /// </summary>
    public async Task EnsureDefaultAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await db.Collections.AnyAsync(c => c.UserId == userId && c.IsDefault, cancellationToken))
        {
            return;
        }

        var collection = Collection.CreateDefault(userId);
        db.Collections.Add(collection);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            db.Collections.Remove(collection); // ще не збережена → просто перестає відстежуватися
            if (!await db.Collections.AnyAsync(c => c.UserId == userId && c.IsDefault, cancellationToken))
            {
                throw; // причина інша — не ховаємо помилку
            }
        }
    }

    /// <summary>Моя колекція для зміни. Чужа приватна — 404 (не видаємо, що вона існує), чужа публічна — 403.</summary>
    public async Task<Collection> GetOwnedAsync(Guid collectionId, Guid userId, CancellationToken cancellationToken)
    {
        var collection = await db.Collections.FirstOrDefaultAsync(c => c.Id == collectionId, cancellationToken);
        if (collection is null || (collection.UserId != userId && !collection.IsPublic))
        {
            throw new NotFoundException("Колекцію не знайдено.");
        }
        if (collection.UserId != userId)
        {
            throw new ForbiddenAccessException("Змінювати колекцію може лише її власник.");
        }
        return collection;
    }

    public async Task<IReadOnlyList<CollectionSummaryDto>> BuildAsync(
        IReadOnlyList<Collection> collections, Guid? recipeId, CancellationToken cancellationToken)
    {
        var ids = collections.Select(c => c.Id).ToList();
        var visibleRecipes = PublicRecipes.Query(db);
        // Один запит на всі колекції: з нього і кількість, і фото першого рецепта, і «чи є цей рецепт»
        var rows = await db.CollectionRecipes.AsNoTracking()
            .Where(x => ids.Contains(x.CollectionId))
            .Join(visibleRecipes, x => x.RecipeId, r => r.Id, (x, r) => new { x.CollectionId, x.RecipeId, x.AddedAt, r.CoverId })
            .ToListAsync(cancellationToken);
        var byCollection = rows.ToLookup(x => x.CollectionId);

        var coverIds = collections.ToDictionary(
            c => c.Id,
            c => c.CoverId ?? byCollection[c.Id].Where(x => x.CoverId.HasValue).OrderBy(x => x.AddedAt).FirstOrDefault()?.CoverId);
        var media = await loader.LoadMediaAsync(coverIds.Values.OfType<Guid>().Distinct().ToList(), cancellationToken);

        return collections.Select(c => new CollectionSummaryDto(
            c.Id,
            c.Name,
            c.Description,
            coverIds[c.Id] is { } coverId ? media.GetValueOrDefault(coverId) : null,
            c.IsPublic,
            c.IsDefault,
            byCollection[c.Id].Count(),
            recipeId is not null && byCollection[c.Id].Any(x => x.RecipeId == recipeId))).ToList();
    }

    public async Task<CollectionSummaryDto> BuildAsync(Collection collection, CancellationToken cancellationToken)
        => (await BuildAsync([collection], null, cancellationToken))[0];
}
