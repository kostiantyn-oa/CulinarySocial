using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Infrastructure.Email;
using CulinarySocial.Infrastructure.Media;
using CulinarySocial.Infrastructure.Persistence;
using CulinarySocial.Infrastructure.Persistence.Interceptors;
using CulinarySocial.Infrastructure.Persistence.Search;
using CulinarySocial.Infrastructure.Persistence.Seeding;
using CulinarySocial.Infrastructure.Persistence.Stats;
using CulinarySocial.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace CulinarySocial.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<AuditableEntityInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(connectionString, npgsql => npgsql
                .MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)
                // Кілька Include-колекцій (групи, кроки, фото, теги рецепта) — окремими запитами,
                // а не одним JOIN з декартовим добутком рядків
                .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>())
            // Дочірні рядки рецепта (кроки, інгредієнти) читаються лише через сам рецепт, на який діє фільтр
            // м'якого видалення, тож попередження EF про «фільтр на обов'язковому зв'язку» тут не актуальне
            .ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)));

        // Обробники залежать від інтерфейсу, а отримують той самий scoped AppDbContext
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<DictionarySeeder>();
        services.AddScoped(sp => new DemoDataSeeder(
            connectionString,
            sp.GetRequiredService<IPasswordHasher>(),
            sp.GetRequiredService<IHtmlSanitizer>(),
            sp.GetRequiredService<TimeProvider>()));

        // Пошук, специфічний для PostgreSQL (ILIKE, pg_trgm)
        services.AddSingleton<IIngredientSearch, IngredientSearch>();
        services.AddSingleton<IRecipeTextSearch, RecipeTextSearch>();

        // Статистика рецептів: атомарний INSERT … ON CONFLICT
        services.AddScoped<IRecipeStatsStore, RecipeStatsStore>();

        // Безпека: без стану, тому singleton
        services.AddSingleton<IPasswordHasher, PasswordHasherService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IOpaqueTokenService, OpaqueTokenService>();
        services.AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>();
        services.AddSingleton<IHtmlSanitizer, HtmlContentSanitizer>();
        services.AddSingleton<IAccessTokenRevoker, AccessTokenRevoker>(); // пам'ятає скасування, тож лише один екземпляр

        // Медіа: обробка зображень і сховище (зараз — диск; хмара — заміною лише цього рядка)
        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();

        // Листи: поки в консоль; заміна на SMTP — лише тут, без змін у бізнес-логіці
        services.AddSingleton<IEmailSender, ConsoleEmailSender>();

        return services;
    }
}
