using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Api.Startup;

/// <summary>
/// Перший адміністратор: при старті API користувач з email з конфігурації (Admin:Email)
/// отримує ролі Admin і Moderator. Спершу треба зареєструватися, потім перезапустити API.
/// </summary>
internal static class AdminRoleInitializer
{
    public static async Task EnsureAdminRolesAsync(this WebApplication app)
    {
        var adminEmail = app.Configuration["Admin:Email"];
        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            return;
        }

        try
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var email = User.NormalizeEmail(adminEmail);

            var user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == email);
            if (user is null)
            {
                app.Logger.LogInformation("Адміністратора з Admin:Email ще не зареєстровано — ролі буде видано після реєстрації та перезапуску.");
                return;
            }

            if (user.HasRole(Role.Admin) && user.HasRole(Role.Moderator))
            {
                return;
            }

            user.AddRole(Role.Admin);
            user.AddRole(Role.Moderator);
            await db.SaveChangesAsync();
            app.Logger.LogInformation("Користувачу @{UserName} видано ролі Admin і Moderator.", user.UserName);
        }
        catch (Exception ex)
        {
            // Недоступна БД не має зупиняти запуск — лише попередження
            app.Logger.LogWarning(ex, "Не вдалося перевірити ролі адміністратора.");
        }
    }
}
