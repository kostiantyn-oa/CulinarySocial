using System.Reflection;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Seeding;
using CulinarySocial.Application.Common.Seeding.Demo;
using CulinarySocial.Application.Common.Time;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Collections;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Notifications;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;
using Shouldly;

namespace CulinarySocial.Application.Tests.Common;

/// <summary>Будує весь набір демо-даних без БД: одруківка в назві інгредієнта впаде тут, а не під час наповнення.</summary>
public class DemoDataTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);
    private static readonly DemoGraph Graph = Build();

    [Fact]
    public void Build_CreatesEverything()
    {
        Graph.Of<User>().Count().ShouldBe(DemoData.Users.Count + DemoData.Readers.Count);
        Graph.Of<Recipe>().Count(r => r.Status == RecipeStatus.Published).ShouldBe(DemoData.Recipes.Count(r => !r.IsDraft));
        Graph.Of<BlogPost>().Count(p => p.Status == Domain.Common.ContentStatus.Published).ShouldBe(DemoData.Posts.Count);
        Graph.Of<MenuSet>().Count(m => m.Status == Domain.Common.ContentStatus.Published).ShouldBe(DemoData.Menus.Count);
        Graph.Of<Review>().Count().ShouldBe(DemoData.Reviews.Count);
    }

    [Fact]
    public void Users_HaveValidUniqueNames()
    {
        var names = Graph.Of<User>().Select(u => u.UserName).ToList();
        names.Distinct().Count().ShouldBe(names.Count);
        names.Where(n => !UserNameRules.IsValidFormat(n) || UserNameRules.IsReserved(n)).ShouldBeEmpty();
    }

    [Fact]
    public void EveryDate_IsUtcAndNotInFuture()
    {
        // Npgsql приймає для timestamptz лише UTC; дата з майбутнього зламала б «5 хв тому»
        var dates = Graph.Rows
            .SelectMany(row => row.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetIndexParameters().Length == 0)
                .Select(p => (Name: $"{row.GetType().Name}.{p.Name}", Value: p.GetValue(row) as DateTimeOffset?)))
            .Concat(Graph.CreatedAt.Select(x => (Name: x.Key.GetType().Name, Value: (DateTimeOffset?)x.Value)))
            .Where(d => d.Value is not null)
            .ToList();

        dates.Where(d => d.Value!.Value.Offset != TimeSpan.Zero || d.Value > Now).Select(d => d.Name).Distinct().ShouldBeEmpty();
    }

    [Fact]
    public void Reviews_AreFromOtherPeopleOncePerRecipeAfterPublication()
    {
        var recipes = Graph.Of<Recipe>().ToDictionary(r => r.Id);
        var reviews = Graph.Of<Review>().ToList();
        reviews.Where(r => recipes[r.RecipeId].AuthorId == r.UserId).ShouldBeEmpty();
        reviews.Where(r => Graph.CreatedAt[r] <= recipes[r.RecipeId].PublishedAt).ShouldBeEmpty();
        reviews.GroupBy(r => (r.RecipeId, r.UserId)).Where(g => g.Count() > 1).ShouldBeEmpty();
        reviews.Where(r => r.IsAuthorsChoice).GroupBy(r => r.RecipeId).Where(g => g.Count() > 1).ShouldBeEmpty();
    }

    [Fact]
    public void People_ActOnlyAfterJoining()
    {
        var joined = Graph.Of<User>().ToDictionary(u => u.Id, u => Graph.CreatedAt[u]);
        Graph.Of<Recipe>().Where(r => Graph.CreatedAt[r] < joined[r.AuthorId]).ShouldBeEmpty();
        Graph.Of<Review>().Where(r => Graph.CreatedAt[r] < joined[r.UserId]).ShouldBeEmpty();
        Graph.Of<Comment>().Where(c => Graph.CreatedAt[c] < joined[c.UserId]).ShouldBeEmpty();
        Graph.Of<RecipeLike>().Where(l => l.CreatedAt < joined[l.UserId]).ShouldBeEmpty();
    }

    [Fact]
    public void Keys_AreUnique()
    {
        NoDuplicates(Graph.Of<Follow>().Select(f => (f.FollowerId, f.FolloweeId)));
        NoDuplicates(Graph.Of<RecipeLike>().Select(l => (l.UserId, l.RecipeId)));
        NoDuplicates(Graph.Of<CollectionRecipe>().Select(x => (x.CollectionId, x.RecipeId)));
        NoDuplicates(Graph.Of<CommentLike>().Select(l => (l.UserId, l.CommentId)));
        NoDuplicates(Graph.Of<RecipeDailyStats>().Select(s => (s.RecipeId, s.Date)));
        NoDuplicates(Graph.Of<Collection>().Where(c => c.IsDefault).Select(c => c.UserId));
        NoDuplicates(Graph.Of<Recipe>().Select(r => r.Slug));
    }

    [Fact]
    public void Counters_MatchRows()
    {
        var likes = Graph.Of<RecipeLike>().CountBy(l => l.RecipeId).ToDictionary();
        foreach (var (entity, _, value) in Graph.Counters.Where(c => c is { Entity: Recipe, Property: nameof(Recipe.LikesCount) }))
        {
            likes.GetValueOrDefault(((Recipe)entity).Id).ShouldBe((int)value);
        }

        // Графік у Студії має зійтися з лічильником лайків
        Graph.Of<RecipeDailyStats>().Sum(s => s.Likes).ShouldBe(Graph.Of<RecipeLike>().Count());
        Graph.Of<RecipeDailyStats>().Where(s => s.Date > KyivTime.DateOf(Now) || s.Views < s.Likes).ShouldBeEmpty();
    }

    [Fact]
    public void DietLabels_MatchDescriptions()
    {
        var vegan = Graph.Of<User>().Single(u => u.UserName == DemoData.Sofiia).Id;
        Graph.Of<Recipe>().Where(r => r.AuthorId == vegan && !r.IsVegan).Select(r => r.Title).ShouldBeEmpty();
        Graph.Of<Recipe>().Where(r => r.IsSignature).GroupBy(r => r.AuthorId)
            .Where(g => g.Count() > RecipeConstraints.MaxSignatureRecipes).ShouldBeEmpty();
    }

    [Fact]
    public void Notifications_AreForDemoUsersAboutOthersActions()
    {
        var users = Graph.Of<User>().Select(u => u.Id).ToHashSet();
        var items = DemoNotifications.Build(
            new DemoActivity(
                users,
                Graph.Of<Recipe>().Where(r => r.Status == RecipeStatus.Published).ToList(), Graph.Of<BlogPost>().ToList(), Graph.Of<MenuSet>().ToList(),
                Graph.Of<Follow>().ToList(), Graph.Of<Review>().ToList(), Graph.Of<Comment>().ToList()),
            Now);

        (items.Count > 0).ShouldBeTrue();
        items.Where(n => n.ActorId is null || n.ActorId == n.UserId || !users.Contains(n.UserId)).ShouldBeEmpty();
        items.Where(n => n.CreatedAt > Now || n.ReadAt > Now).ShouldBeEmpty();
        // Про те, що з'явилося до підписки, не сповіщаємо
        var follows = Graph.Of<Follow>().ToDictionary(f => (f.FollowerId, f.FolloweeId), f => f.CreatedAt);
        items.Where(n => n.Type == NotificationType.NewRecipe && follows[(n.UserId, n.ActorId!.Value)] >= n.CreatedAt).ShouldBeEmpty();
    }

    [Fact]
    public void Moderation_ReportsAreValidAndUnique()
    {
        var users = Graph.Of<User>().ToDictionary(u => u.UserName, u => u.Id);
        var recipes = Graph.Of<Recipe>().ToDictionary(r => r.Title, r => r.Id);
        var rows = DemoModeration.Build(users, recipes[DemoModeration.BorshchTitle], recipes[DemoModeration.KulishTitle], new HashSet<string>(), Now);

        var reports = rows.Select(r => r.Entity).OfType<Report>().ToList();
        NoDuplicates(reports.Select(r => (r.ReporterId, r.TargetType, r.TargetId)));
        reports.Where(r => r.TargetId == r.ReporterId || r.CreatedAt > Now).ShouldBeEmpty();
        // Пропозиції мають бути справді новими, інакше завадить унікальний індекс назв
        DemoModeration.SuggestedIngredients.Where(name => DictionarySeedData.Ingredients.Any(i => i.Name == name)).ShouldBeEmpty();
    }

    private static void NoDuplicates<T>(IEnumerable<T> keys)
        => keys.GroupBy(k => k).Where(g => g.Count() > 1).ShouldBeEmpty();

    private static DemoGraph Build()
    {
        var categories = DictionarySeedData.IngredientCategories.ToDictionary(c => c.Name, c => new IngredientCategory(c.Name, c.Slug, 0));
        var allergens = DictionarySeedData.Allergens.ToDictionary(a => a.Slug!, a => new Allergen(a.Name, a.Slug!, 0));
        var ingredients = DictionarySeedData.Ingredients.Select(seed =>
        {
            var item = Ingredient.Create(
                seed.Name, categories[seed.Category].Id, seed.Diet == SeedDiet.Vegan, seed.Diet != SeedDiet.Animal, seed.IsBasic);
            item.SetAllergens(seed.Allergens.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(code => allergens[code]));
            return item;
        }).ToList();

        return new DemoGraphBuilder(
            new DemoDictionaries(
                ingredients,
                DictionarySeedData.Units.Select(u => new Unit(u.Name, u.Abbreviation, Enum.Parse<UnitGroup>(u.Group), u.FactorToBase)).ToList(),
                DictionarySeedData.Categories.Select(c => new Category(c.Name, c.Slug, 0)).ToList(),
                DictionarySeedData.Cuisines.Select(c => new Cuisine(c.Name, c.Slug, 0)).ToList(),
                DictionarySeedData.Tags.Select(t => new Tag(t.Name, t.Slug, 0)).ToList(),
                allergens.Values.ToList()),
            new PassThroughSanitizer(), () => "hash", new HashSet<string>(), Now).Build();
    }

    private sealed class PassThroughSanitizer : IHtmlSanitizer
    {
        public string? Sanitize(string? html) => html;
        public string? SanitizeArticle(string? html) => html;
    }
}
