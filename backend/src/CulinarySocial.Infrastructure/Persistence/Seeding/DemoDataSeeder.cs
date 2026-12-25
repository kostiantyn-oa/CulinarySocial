using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Seeding.Demo;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Dictionaries;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Infrastructure.Persistence.Seeding;

/// <param name="RemovedRecipes">Назви рецептів, прибраних із сайту перед наповненням</param>
public sealed record DemoSeedResult(bool AlreadySeeded, DemoGraph? Graph, IReadOnlyList<string> RemovedRecipes);

/// <summary>
/// Записує демо-дані одним SaveChanges в одній транзакції: або все, або нічого.
/// Контекст створюється окремо, без AuditableEntityInterceptor, бо той поставив би всім рядкам дату «зараз».
/// </summary>
public sealed class DemoDataSeeder(string connectionString, IPasswordHasher passwordHasher, IHtmlSanitizer sanitizer, TimeProvider timeProvider)
{
    public async Task<DemoSeedResult> SeedAsync(string password, bool replaceRecipes, CancellationToken cancellationToken = default)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
            .Options;
        await using var db = new AppDbContext(options);

        // Повторний запуск нічого не робить: інакше зникли б додані вручну фото
        if (await db.Users.AnyAsync(u => u.Email.EndsWith(DemoUser.EmailDomain), cancellationToken))
        {
            return new DemoSeedResult(true, null, []);
        }

        var now = timeProvider.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var removed = new List<string>();
        if (replaceRecipes)
        {
            // М'яке видалення, як кнопкою «Видалити»: рядки лишаються в БД, відгуки не втрачають посилань
            removed = await db.Recipes.Select(r => r.Title).ToListAsync(cancellationToken);
            await db.Recipes.ExecuteUpdateAsync(s => s.SetProperty(r => r.DeletedAt, (DateTimeOffset?)now), cancellationToken);
        }

        var graph = new DemoGraphBuilder(
            await LoadDictionariesAsync(db, cancellationToken), sanitizer, () => passwordHasher.Hash(password),
            await LoadSlugsAsync(db, cancellationToken), now).Build();

        db.AddRange(graph.Rows);
        foreach (var (entity, property, value) in graph.Counters)
        {
            db.Entry(entity).Property(property).CurrentValue = value;
        }
        foreach (var entry in db.ChangeTracker.Entries<IAuditable>().Where(e => e.State == EntityState.Added))
        {
            var date = graph.CreatedAt.GetValueOrDefault(entry.Entity, now);
            entry.Property(nameof(IAuditable.CreatedAt)).CurrentValue = date;
            entry.Property(nameof(IAuditable.UpdatedAt)).CurrentValue = date;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new DemoSeedResult(false, graph, removed);
    }

    private static async Task<DemoDictionaries> LoadDictionariesAsync(AppDbContext db, CancellationToken cancellationToken)
        => new(
            await db.Ingredients.Include(i => i.Allergens).Where(i => i.Status == IngredientStatus.Approved).ToListAsync(cancellationToken),
            await db.Units.ToListAsync(cancellationToken),
            await db.Categories.ToListAsync(cancellationToken),
            await db.Cuisines.ToListAsync(cancellationToken),
            await db.Tags.ToListAsync(cancellationToken),
            await db.Allergens.ToListAsync(cancellationToken));

    /// <summary>Зайняті адреси, разом із м'яко видаленими записами: slug унікальний у БД.</summary>
    private static async Task<HashSet<string>> LoadSlugsAsync(AppDbContext db, CancellationToken cancellationToken)
        =>
        [
            .. await db.Recipes.IgnoreQueryFilters().Select(r => r.Slug).ToListAsync(cancellationToken),
            .. await db.BlogPosts.IgnoreQueryFilters().Select(p => p.Slug).ToListAsync(cancellationToken),
            .. await db.MenuSets.IgnoreQueryFilters().Select(m => m.Slug).ToListAsync(cancellationToken),
        ];
}
