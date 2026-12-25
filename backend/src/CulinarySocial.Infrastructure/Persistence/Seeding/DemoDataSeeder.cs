using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Seeding.Demo;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Infrastructure.Persistence.Seeding;

/// <param name="RemovedRecipes">Назви рецептів, прибраних із сайту перед наповненням</param>
/// <param name="Graph">null — демо-дані вже були в базі</param>
/// <param name="Notifications">Скільки сповіщень додано</param>
/// <param name="ModerationItems">Скільки записів додано в черги модератора</param>
public sealed record DemoSeedResult(DemoGraph? Graph, IReadOnlyList<string> RemovedRecipes, int Notifications, int ModerationItems);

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

        var now = timeProvider.GetUtcNow();

        // Повторний запуск не чіпає наявного (інакше зникли б додані вручну фото), лише додає те, чого ще немає
        if (await db.Users.AnyAsync(u => u.Email.EndsWith(DemoUser.EmailDomain), cancellationToken))
        {
            return new DemoSeedResult(null, [], await AddNotificationsAsync(db, now, cancellationToken), await AddModerationAsync(db, now, cancellationToken));
        }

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
        var notifications = await AddNotificationsAsync(db, now, cancellationToken);
        var moderation = await AddModerationAsync(db, now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new DemoSeedResult(graph, removed, notifications, moderation);
    }

    /// <summary>Скарги й пропозиції інгредієнтів — щоб у панелі модерації було що показати. Лише поки скарг немає зовсім.</summary>
    private static async Task<int> AddModerationAsync(AppDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await db.Reports.AnyAsync(cancellationToken))
        {
            return 0;
        }

        var users = await db.Users.Where(u => u.Email.EndsWith(DemoUser.EmailDomain)).ToDictionaryAsync(u => u.UserName, u => u.Id, cancellationToken);
        var recipes = await db.Recipes.Where(r => r.Status == RecipeStatus.Published && (r.Title == DemoModeration.BorshchTitle || r.Title == DemoModeration.KulishTitle))
            .Select(r => new { r.Id, r.Title }).ToListAsync(cancellationToken);
        if (!users.ContainsKey(DemoModeration.SpammerUserName)
            || recipes.Find(r => r.Title == DemoModeration.BorshchTitle) is not { } borshch || recipes.Find(r => r.Title == DemoModeration.KulishTitle) is not { } kulish)
        {
            return 0; // демо-рецепти перейменовано або видалено
        }

        var suggested = DemoModeration.SuggestedIngredients.ToList();
        var existing = (await db.Ingredients.Where(i => suggested.Contains(i.Name)).Select(i => i.Name).ToListAsync(cancellationToken)).ToHashSet();
        var rows = DemoModeration.Build(users, borshch.Id, kulish.Id, existing, now);
        foreach (var (entity, createdAt) in rows)
        {
            db.Add(entity);
            if (entity is IAuditable)
            {
                db.Entry(entity).Property(nameof(IAuditable.CreatedAt)).CurrentValue = createdAt;
                db.Entry(entity).Property(nameof(IAuditable.UpdatedAt)).CurrentValue = createdAt;
            }
        }
        await db.SaveChangesAsync(cancellationToken);
        return rows.Count;
    }

    private static async Task<int> AddNotificationsAsync(AppDbContext db, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var userIds = (await db.Users.Where(u => u.Email.EndsWith(DemoUser.EmailDomain)).Select(u => u.Id).ToListAsync(cancellationToken)).ToHashSet();
        if (await db.Notifications.AnyAsync(n => userIds.Contains(n.UserId), cancellationToken))
        {
            return 0;
        }

        var notifications = DemoNotifications.Build(
            new DemoActivity(
                userIds,
                await db.Recipes.AsNoTracking().Where(r => r.Status == RecipeStatus.Published).ToListAsync(cancellationToken),
                await db.BlogPosts.AsNoTracking().Where(p => p.Status == ContentStatus.Published).ToListAsync(cancellationToken),
                await db.MenuSets.AsNoTracking().Where(m => m.Status == ContentStatus.Published).ToListAsync(cancellationToken),
                await db.Follows.AsNoTracking().ToListAsync(cancellationToken),
                await db.Reviews.AsNoTracking().ToListAsync(cancellationToken),
                await db.Comments.AsNoTracking().Where(c => !c.IsDeleted).ToListAsync(cancellationToken)),
            now);
        db.Notifications.AddRange(notifications);
        await db.SaveChangesAsync(cancellationToken);
        return notifications.Count;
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
