using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Collections;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;
using CulinarySocial.Infrastructure.Persistence.Seeding;

namespace CulinarySocial.Api.Startup;

/// <summary>
/// Наповнення БД демо-даними: dotnet run … -- --seed-demo [--replace-recipes].
/// Окрема команда, а не дія при старті: сайт сам ніколи не створює вигаданих людей. Лише для розробки.
/// Пароль демо-акаунтів — у user-secrets (Demo:Password), щоб не потрапив у репозиторій.
/// </summary>
internal static class DemoDataInitializer
{
    private const string Command = "--seed-demo";
    private const string ReplaceRecipes = "--replace-recipes";

    public static bool IsRequested(string[] args) => args.Contains(Command);

    public static async Task SeedDemoDataAsync(this WebApplication app, string[] args)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.Logger.LogError("Демо-дані можна додати лише в середовищі Development.");
            return;
        }

        var password = app.Configuration["Demo:Password"];
        if (password is not { Length: >= UserConstraints.PasswordMinLength and <= UserConstraints.PasswordMaxLength }
            || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            app.Logger.LogError("Задайте Demo:Password в user-secrets: щонайменше {Length} символів, літера й цифра.", UserConstraints.PasswordMinLength);
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(password, args.Contains(ReplaceRecipes));
        if (result.Graph is not { } graph)
        {
            app.Logger.LogInformation("Демо-дані вже є в базі — їх не змінено. Додано сповіщень: {Count}, записів у черги модератора: {Moderation}.",
                result.Notifications, result.ModerationItems);
            return;
        }

        if (result.RemovedRecipes.Count > 0)
        {
            app.Logger.LogInformation("Прибрано з сайту попередні рецепти ({Count}): {Titles}", result.RemovedRecipes.Count, string.Join("; ", result.RemovedRecipes));
        }
        app.Logger.LogInformation(
            "Демо-дані додано: користувачів {Users}, рецептів {Recipes}, постів {Posts}, сетів {Menus}, колекцій {Collections}, відгуків {Reviews}, коментарів {Comments}, лайків рецептів {Likes}, підписок {Follows}, сповіщень {Notifications}, у чергах модератора {Moderation}.",
            graph.Of<User>().Count(), graph.Of<Recipe>().Count(), graph.Of<BlogPost>().Count(), graph.Of<MenuSet>().Count(),
            graph.Of<Collection>().Count(c => !c.IsDefault), graph.Of<Review>().Count(), graph.Of<Comment>().Count(),
            graph.Of<RecipeLike>().Count(), graph.Of<Follow>().Count(), result.Notifications, result.ModerationItems);
    }
}
