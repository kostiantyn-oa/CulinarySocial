using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Common.Seeding.Demo;

// Опис демо-даних. Дати — «скільки днів тому»: стрічка, «Популярне за тиждень» і графіки завжди свіжі.

public sealed record DemoChef(ChefSpecialization[] Specializations, string Experience, string Workplace);

/// <param name="Key">Ім'я користувача; пошта — {Key}@demo.test</param>
public sealed record DemoUser(
    string Key, string DisplayName, string City, string Bio, int JoinedDaysAgo, DemoChef? Chef = null,
    Diet[]? Diets = null, string[]? Allergens = null)
{
    public const string EmailDomain = "@demo.test";

    public string Email => Key + EmailDomain;
}

/// <param name="Ingredients">Рядок — «Назва | 400 г | примітка»; «# Група»; «~» — не основний, «?» — необов'язковий</param>
/// <param name="Steps">«Текст [20 хв]» — крок із таймером</param>
public sealed record DemoRecipe(
    string Key, string Author, string Title, string Description, string Category, string Cuisine, Difficulty Difficulty,
    int PrepMinutes, int CookMinutes, int Servings, int DaysAgo, string[] Tags, string Ingredients, string[] Steps,
    string? Tips = null, string? Story = null, bool IsSignature = false, bool IsDraft = false);

/// <param name="Html">{recipe:ключ} — картка рецепта</param>
public sealed record DemoPost(string Key, string Author, string Title, int DaysAgo, string[] Tags, string Html);

public sealed record DemoMenuSection(string? Title, string[] Recipes);

public sealed record DemoMenu(
    string Key, string Author, string Title, string Description, MenuLayout Layout, int DaysAgo, string[] Tags, DemoMenuSection[] Sections);

public sealed record DemoReview(
    string Recipe, string User, int Rating, int DaysAgo, string Text, string? Reply = null, bool IsAuthorsChoice = false);

/// <param name="Target">recipe:ключ, post:ключ або menu:ключ</param>
public sealed record DemoComment(string Target, string User, int DaysAgo, string Text, params DemoReply[] Replies);

public sealed record DemoReply(string User, string Text);

public sealed record DemoCollection(string User, string Name, string Description, bool IsPublic, string[] Recipes);

public sealed record DemoVerification(string User, int DaysAgo, string Text);
