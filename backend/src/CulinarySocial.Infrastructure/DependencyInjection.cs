using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Infrastructure.Email;
using CulinarySocial.Infrastructure.Persistence;
using CulinarySocial.Infrastructure.Persistence.Interceptors;
using CulinarySocial.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CulinarySocial.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<AuditableEntityInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName))
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));

        // Обробники залежать від інтерфейсу, а отримують той самий scoped AppDbContext
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // Безпека: без стану, тому singleton
        services.AddSingleton<IPasswordHasher, PasswordHasherService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IOpaqueTokenService, OpaqueTokenService>();
        services.AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>();

        // Листи: поки в консоль; заміна на SMTP — лише тут, без змін у бізнес-логіці
        services.AddSingleton<IEmailSender, ConsoleEmailSender>();

        return services;
    }
}
