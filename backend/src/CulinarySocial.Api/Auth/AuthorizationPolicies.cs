using CulinarySocial.Domain.Users;

namespace CulinarySocial.Api.Auth;

/// <summary>Політики доступу: [Authorize(Policy = AuthorizationPolicies.Chef)].</summary>
public static class AuthorizationPolicies
{
    public const string Chef = nameof(Role.Chef);
    public const string Moderator = nameof(Role.Moderator);
    public const string Admin = nameof(Role.Admin);

    public static void AddAppPolicies(this IServiceCollection services)
        => services.AddAuthorizationBuilder()
            .AddPolicy(Chef, p => p.RequireRole(nameof(Role.Chef)))
            // адміністратор має всі можливості модератора
            .AddPolicy(Moderator, p => p.RequireRole(nameof(Role.Moderator), nameof(Role.Admin)))
            .AddPolicy(Admin, p => p.RequireRole(nameof(Role.Admin)));
}
