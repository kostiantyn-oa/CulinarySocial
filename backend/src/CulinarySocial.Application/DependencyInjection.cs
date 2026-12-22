using System.Globalization;
using CulinarySocial.Application.Common.Behaviors;
using CulinarySocial.Application.Features.Adaptations;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Application.Features.Auth.Common;
using CulinarySocial.Application.Features.Auth.Google;
using CulinarySocial.Application.Features.Collections;
using CulinarySocial.Application.Features.Comments;
using CulinarySocial.Application.Features.Me;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Reviews;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CulinarySocial.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, string? mediatRLicenseKey)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            if (!string.IsNullOrWhiteSpace(mediatRLicenseKey))
            {
                cfg.LicenseKey = mediatRLicenseKey;
            }

            cfg.RegisterServicesFromAssembly(assembly);
            // Кожна команда/запит перед обробником проходить валідацію
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // Стандартні повідомлення FluentValidation українською
        ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("uk");

        // Абстракція часу: у тестах можна підставити фіксований час
        services.AddSingleton(TimeProvider.System);

        // Спільні сервіси автентифікації
        services.AddScoped<AuthSessionIssuer>();
        services.AddScoped<EmailConfirmationService>();
        services.AddScoped<UserNameGenerator>();
        services.AddScoped<AvatarUrlResolver>();

        // Мій акаунт
        services.AddScoped<MyProfileReader>();
        services.AddScoped<DietProfileReader>();

        // Рецепти
        services.AddScoped<RecipeSlugGenerator>();
        services.AddScoped<RecipeContentWriter>();
        services.AddScoped<RecipeEditorReader>();
        services.AddScoped<RecipeCardLoader>();
        services.AddScoped<RecipeCounters>();

        // Відгуки
        services.AddScoped<ReviewReader>();

        // Коментарі
        services.AddScoped<CommentReader>();

        // Колекції
        services.AddScoped<CollectionReader>();

        // Culinary Assistant
        services.AddScoped<AssistantContext>();
        services.AddScoped<AssistantQuota>();
        services.AddScoped<AssistantRunner>();
        services.AddScoped<AdaptationReader>();

        return services;
    }
}
