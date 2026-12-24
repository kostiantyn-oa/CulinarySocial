using CulinarySocial.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Infrastructure.Persistence.Stats;

/// <summary>Значення в запитах — параметри (ExecuteSqlAsync з FormattableString), а не склеювання рядків.</summary>
internal sealed class RecipeStatsStore(AppDbContext db) : IRecipeStatsStore
{
    public Task AddViewAsync(Guid recipeId, DateOnly date, CancellationToken cancellationToken)
        => db.Database.ExecuteSqlAsync($"""
            INSERT INTO "RecipeDailyStats" ("RecipeId", "Date", "Views", "Likes", "Saves")
            VALUES ({recipeId}, {date}, 1, 0, 0)
            ON CONFLICT ("RecipeId", "Date") DO UPDATE SET "Views" = "RecipeDailyStats"."Views" + 1
            """, cancellationToken);

    public Task RefreshDayAsync(
        IReadOnlyCollection<Guid> recipeIds, DateOnly date, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var ids = recipeIds.ToArray();
        return db.Database.ExecuteSqlAsync($"""
            INSERT INTO "RecipeDailyStats" ("RecipeId", "Date", "Views", "Likes", "Saves")
            SELECT r."Id", {date}, 0,
                (SELECT count(*) FROM "RecipeLikes" l
                    WHERE l."RecipeId" = r."Id" AND l."CreatedAt" >= {from} AND l."CreatedAt" < {to}),
                (SELECT count(DISTINCT c."UserId") FROM "CollectionRecipes" x
                    JOIN "Collections" c ON c."Id" = x."CollectionId"
                    WHERE x."RecipeId" = r."Id" AND x."AddedAt" >= {from} AND x."AddedAt" < {to})
            FROM "Recipes" r
            WHERE r."Id" = ANY({ids})
            ON CONFLICT ("RecipeId", "Date") DO UPDATE SET "Likes" = EXCLUDED."Likes", "Saves" = EXCLUDED."Saves"
            """, cancellationToken);
    }

    public async Task BackfillAsync(CancellationToken cancellationToken)
    {
        if (await db.RecipeDailyStats.AnyAsync(cancellationToken))
        {
            return;
        }

        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "RecipeDailyStats" ("RecipeId", "Date", "Views", "Likes", "Saves")
            SELECT a."RecipeId", a."Date", 0, sum(a."Likes"), sum(a."Saves")
            FROM (
                SELECT l."RecipeId", (l."CreatedAt" AT TIME ZONE 'Europe/Kyiv')::date AS "Date", count(*) AS "Likes", 0 AS "Saves"
                FROM "RecipeLikes" l
                GROUP BY 1, 2
                UNION ALL
                SELECT x."RecipeId", (x."AddedAt" AT TIME ZONE 'Europe/Kyiv')::date, 0, count(DISTINCT c."UserId")
                FROM "CollectionRecipes" x
                JOIN "Collections" c ON c."Id" = x."CollectionId"
                GROUP BY 1, 2
            ) a
            GROUP BY 1, 2
            ON CONFLICT ("RecipeId", "Date") DO NOTHING
            """, cancellationToken);
    }
}
