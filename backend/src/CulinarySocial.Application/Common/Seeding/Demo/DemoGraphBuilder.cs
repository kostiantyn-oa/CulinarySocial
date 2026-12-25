using System.Globalization;
using System.Text.RegularExpressions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Text;
using CulinarySocial.Application.Common.Time;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Collections;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Common.Seeding.Demo;

/// <summary>Довідники з БД, на які посилаються демо-рецепти.</summary>
public sealed record DemoDictionaries(
    IReadOnlyCollection<Ingredient> Ingredients, IReadOnlyCollection<Unit> Units, IReadOnlyCollection<Category> Categories,
    IReadOnlyCollection<Cuisine> Cuisines, IReadOnlyCollection<Tag> Tags, IReadOnlyCollection<Allergen> Allergens);

/// <summary>Усе, що треба записати в БД.</summary>
public sealed class DemoGraph
{
    /// <summary>Сутності в порядку залежностей</summary>
    public List<object> Rows { get; } = [];
    /// <summary>Дата створення: звичайно її ставить інтерсептор «зараз», а демо-дані мають бути розкладені в часі</summary>
    public Dictionary<object, DateTimeOffset> CreatedAt { get; } = new(ReferenceEqualityComparer.Instance);
    /// <summary>Денормалізовані лічильники — пораховані з тих самих рядків</summary>
    public List<(object Entity, string Property, object Value)> Counters { get; } = [];

    public IEnumerable<T> Of<T>() => Rows.OfType<T>();
}

/// <summary>
/// Перетворює опис із DemoData на доменні сутності. Рецепти, відгуки й сети створюються тими самими методами,
/// що й на сайті, тож правила домену (ліміти, умови публікації, мітки дієт) діють і тут.
/// Випадковість — з фіксованим початковим числом: повторний запуск дає ту саму картину.
/// </summary>
public sealed partial class DemoGraphBuilder(
    DemoDictionaries dictionaries, IHtmlSanitizer sanitizer, Func<string> hashPassword, IReadOnlySet<string> takenSlugs, DateTimeOffset now)
{
    private readonly DemoGraph _graph = new();
    private readonly Random _random = new(2026);
    private readonly Dictionary<string, User> _users = [];
    private readonly Dictionary<string, DateTimeOffset> _joined = [];
    private readonly Dictionary<string, Recipe> _recipes = [];
    private readonly Dictionary<string, BlogPost> _posts = [];
    private readonly Dictionary<string, MenuSet> _menus = [];
    private readonly HashSet<string> _slugs = [.. takenSlugs];

    [GeneratedRegex(@"\s*\[(\d+) хв\]$")]
    private static partial Regex Timer();

    [GeneratedRegex(@"\{recipe:([\w-]+)\}")]
    private static partial Regex RecipeMark();

    public DemoGraph Build()
    {
        AddUsers();
        AddRecipes();
        AddPosts();
        AddMenus();
        AddFollows();
        AddReviews();
        AddComments();
        AddRecipeActivity();
        AddPostAndMenuActivity();
        return _graph;
    }

    // ---------- Люди ----------

    private void AddUsers()
    {
        foreach (var demo in DemoData.Users.Concat(DemoData.Readers))
        {
            var joined = At(demo.JoinedDaysAgo);
            var user = User.CreateWithPassword(demo.Email, demo.Key, demo.DisplayName, hashPassword());
            user.ConfirmEmail();
            user.UpdateProfile(demo.DisplayName, demo.Bio, demo.City);
            user.SetDietProfile(
                (demo.Allergens ?? []).Select(slug => Find(dictionaries.Allergens, a => a.Slug, slug, "алерген").Id), demo.Diets ?? [], []);
            Add(user, joined);
            _users[demo.Key] = user;
            _joined[demo.Key] = joined;

            if (demo.Chef is { } chef)
            {
                user.AddRole(Role.Chef);
                var profile = new ChefProfile(user.Id, joined.AddDays(14));
                profile.Update(chef.Specializations, chef.Experience, chef.Workplace);
                Add(profile, joined);
            }
        }

        var verification = DemoData.Verification;
        Add(VerificationRequest.Create(_users[verification.User].Id, verification.Text, [], []), At(verification.DaysAgo));
    }

    private void AddFollows()
    {
        foreach (var (followerKey, follower) in _users)
        {
            foreach (var author in DemoData.Users.Where(u => u.Key != followerKey))
            {
                var chance = author.Chef is not null ? 0.62 : DemoData.Recipes.Any(r => r.Author == author.Key) ? 0.35 : 0.08;
                if (_random.NextDouble() < chance)
                {
                    var from = Later(_joined[followerKey], _joined[author.Key]);
                    Add(Follow.Create(follower.Id, _users[author.Key].Id, Between(from, now)));
                }
            }
        }
    }

    // ---------- Рецепти, пости, сети ----------

    private void AddRecipes()
    {
        foreach (var demo in DemoData.Recipes)
        {
            var recipe = Recipe.CreateDraft(_users[demo.Author].Id, demo.Title, NextSlug(demo.Title, "recipe"));
            recipe.UpdateDetails(new RecipeDetails(
                demo.Title, demo.Description, null,
                Find(dictionaries.Cuisines, c => c.Name, demo.Cuisine, "кухню").Id,
                Find(dictionaries.Categories, c => c.Name, demo.Category, "категорію").Id,
                demo.Difficulty, demo.PrepMinutes, demo.CookMinutes == 0 ? null : demo.CookMinutes, demo.Servings, null));
            recipe.UpdateTexts(sanitizer.Sanitize(demo.Tips), sanitizer.Sanitize(demo.Story));

            var (groups, used) = ParseIngredients(demo.Ingredients);
            recipe.SetIngredientGroups(groups);
            recipe.ApplyDietLabels(DietLabels.Calculate(used.DistinctBy(i => i.Id).Select(IngredientFacts.From).ToList()));
            recipe.SetSteps(demo.Steps.Select(ParseStep).ToList());
            recipe.SetTags(TagIds(demo.Tags));
            recipe.SetSignature(demo.IsSignature);

            var published = At(demo.DaysAgo);
            if (!demo.IsDraft)
            {
                recipe.Publish(published);
            }
            Add(recipe, published);
            _recipes[demo.Key] = recipe;
        }
    }

    /// <summary>«~Мед | 2 ст. л. | рідкий» → рядок інгредієнта; «# Для тіста» — нова група.</summary>
    private (List<IngredientGroupInput> Groups, List<Ingredient> Used) ParseIngredients(string text)
    {
        var groups = new List<IngredientGroupInput>();
        var used = new List<Ingredient>();
        var rows = new List<RecipeIngredientInput>();
        string? title = null;

        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line.StartsWith('#'))
            {
                CloseGroup();
                title = line[1..].Trim();
                continue;
            }

            var parts = line.TrimStart('~', '?').Split('|', StringSplitOptions.TrimEntries);
            var ingredient = Find(dictionaries.Ingredients, i => i.Name, parts[0], "інгредієнт");
            var (amount, unitId) = parts.Length > 1 ? ParseAmount(parts[1]) : (null, null);
            var isOptional = line.StartsWith('?');
            var isMain = !isOptional && !line.StartsWith('~') && !ingredient.IsBasic;
            rows.Add(new RecipeIngredientInput(null, ingredient.Id, amount, unitId, parts.Length > 2 ? parts[2] : null, isOptional, isMain));
            used.Add(ingredient);
        }
        CloseGroup();
        return (groups, used);

        void CloseGroup()
        {
            if (rows.Count > 0)
            {
                groups.Add(new IngredientGroupInput(null, title, rows.ToList()));
                rows.Clear();
            }
        }
    }

    private (decimal? Amount, Guid? UnitId) ParseAmount(string text)
    {
        var space = text.IndexOf(' ', StringComparison.Ordinal);
        return (decimal.Parse(text[..space], CultureInfo.InvariantCulture),
            Find(dictionaries.Units, u => u.Abbreviation, text[(space + 1)..], "одиницю").Id);
    }

    private static StepInput ParseStep(string text)
    {
        var timer = Timer().Match(text);
        return timer.Success
            ? new StepInput(null, text[..timer.Index], null, int.Parse(timer.Groups[1].Value, CultureInfo.InvariantCulture) * 60)
            : new StepInput(null, text, null, null);
    }

    private void AddPosts()
    {
        foreach (var demo in DemoData.Posts)
        {
            var html = RecipeMark().Replace(demo.Html, m => $"<div data-embed=\"recipe\" data-id=\"{RecipeOf(m.Groups[1].Value).Id}\"></div>");
            var clean = ArticleContent.Normalize(sanitizer.SanitizeArticle(html), _ => true);
            var text = ArticleContent.PlainText(clean);
            var recipeIds = ArticleContent.Ids(ArticleContent.Embeds(clean), EmbedKind.Recipe);

            var post = BlogPost.CreateDraft(_users[demo.Author].Id, demo.Title, NextSlug(demo.Title, "post"));
            post.Update(demo.Title, null,
                new BlogContent(clean, ArticleContent.Excerpt(text), ArticleContent.ReadingMinutes(text), recipeIds), TagIds(demo.Tags));
            var published = At(demo.DaysAgo);
            post.Publish(published);
            Add(post, published);
            _posts[demo.Key] = post;
        }
    }

    private void AddMenus()
    {
        foreach (var demo in DemoData.Menus)
        {
            var menu = MenuSet.CreateDraft(_users[demo.Author].Id, demo.Title, NextSlug(demo.Title, "menu"));
            menu.Update(demo.Title, demo.Description, null, demo.Layout,
                demo.Sections.Select(s => new MenuSectionInput(s.Title, s.Recipes.Select(key => RecipeOf(key).Id).ToList())).ToList(), TagIds(demo.Tags));
            var published = At(demo.DaysAgo);
            menu.Publish(published);
            Add(menu, published);
            _menus[demo.Key] = menu;
        }
    }

    // ---------- Відгуки й коментарі ----------

    private void AddReviews()
    {
        foreach (var demo in DemoData.Reviews)
        {
            var recipe = RecipeOf(demo.Recipe);
            var date = Later(At(demo.DaysAgo), recipe.PublishedAt!.Value.AddMinutes(30));
            var review = Review.Create(recipe.Id, _users[demo.User].Id, demo.Rating, demo.Text, []);
            if (demo.Reply is not null)
            {
                review.SetAuthorReply(demo.Reply, Between(date, Earlier(date.AddHours(20), now)));
            }
            review.SetAuthorsChoice(demo.IsAuthorsChoice);
            Add(review, date);
        }

        foreach (var group in _graph.Of<Review>().GroupBy(r => r.RecipeId).ToList())
        {
            var recipe = _recipes.Values.Single(r => r.Id == group.Key);
            Count(recipe, nameof(recipe.RatingCount), group.Count());
            Count(recipe, nameof(recipe.RatingAverage), Math.Round((decimal)group.Average(r => r.Rating), 2));
        }
    }

    private void AddComments()
    {
        foreach (var demo in DemoData.Comments)
        {
            var key = demo.Target[(demo.Target.IndexOf(':', StringComparison.Ordinal) + 1)..];
            var userId = _users[demo.User].Id;
            var (comment, published) = demo.Target.Split(':')[0] switch
            {
                "post" => (Comment.ForPost(_posts[key].Id, userId, demo.Text), _posts[key].PublishedAt!.Value),
                "menu" => (Comment.ForMenu(_menus[key].Id, userId, demo.Text), _menus[key].PublishedAt!.Value),
                _ => (Comment.ForRecipe(RecipeOf(key).Id, userId, demo.Text), RecipeOf(key).PublishedAt!.Value),
            };
            var date = Later(At(demo.DaysAgo), published.AddMinutes(30));
            AddComment(comment, date, demo.User);

            foreach (var answer in demo.Replies)
            {
                date = Between(date.AddMinutes(2), Earlier(date.AddHours(9), now));
                AddComment(comment.Reply(_users[answer.User].Id, answer.Text), date, answer.User);
            }
        }
    }

    private void AddComment(Comment comment, DateTimeOffset date, string author)
    {
        Add(comment, date);
        foreach (var (key, user) in _users)
        {
            if (key != author && _random.NextDouble() < 0.12)
            {
                Add(new CommentLike(user.Id, comment.Id, Between(date, now)));
            }
        }
    }

    // ---------- Лайки, збереження, перегляди ----------

    private void AddRecipeActivity()
    {
        var saves = _recipes.Values.ToDictionary(r => r.Id, _ => new List<(Guid UserId, DateTimeOffset At)>());

        foreach (var demo in DemoData.Collections)
        {
            var user = _users[demo.User];
            var recipes = demo.Recipes.Select(RecipeOf).ToList();
            var created = Later(At(_random.Next(8, 40)), _joined[demo.User]);
            var collection = Collection.Create(user.Id, demo.Name, demo.Description, null, demo.IsPublic);
            Add(collection, created);
            foreach (var recipe in recipes)
            {
                Save(collection, recipe, Between(Later(created, recipe.PublishedAt!.Value), now));
            }
        }

        var defaults = new Dictionary<string, Collection>();
        foreach (var (key, user) in _users)
        {
            defaults[key] = Collection.CreateDefault(user.Id);
            Add(defaults[key], _joined[key]);
        }

        foreach (var demo in DemoData.Recipes.Where(r => !r.IsDraft))
        {
            var recipe = RecipeOf(demo.Key);
            var published = recipe.PublishedAt!.Value;
            // Нові рецепти ще не встигли зібрати всі лайки, фірмові популярніші
            var popularity = Math.Min(0.92, (0.3 + (_random.NextDouble() * 0.4) + (demo.IsSignature ? 0.2 : 0)) * Math.Min(1, 0.45 + (demo.DaysAgo / 20.0)));
            var likes = new List<DateTimeOffset>();

            foreach (var (key, user) in _users.Where(u => u.Key != demo.Author))
            {
                var from = Later(published, _joined[key]);
                if (_random.NextDouble() < popularity)
                {
                    likes.Add(Fresh(from));
                    Add(new RecipeLike(user.Id, recipe.Id, likes[^1]));
                }
                if (_random.NextDouble() < popularity * 0.4)
                {
                    Save(defaults[key], recipe, Fresh(from));
                }
            }

            Count(recipe, nameof(recipe.LikesCount), likes.Count);
            Count(recipe, nameof(recipe.SavesCount), saves[recipe.Id].Select(s => s.UserId).Distinct().Count());
            AddDailyStats(recipe, popularity, likes, saves[recipe.Id]);
        }

        void Save(Collection collection, Recipe recipe, DateTimeOffset date)
        {
            Add(new CollectionRecipe(collection.Id, recipe.Id, date));
            saves[recipe.Id].Add((collection.UserId, date));
        }
    }

    /// <summary>Перегляди по днях: сплеск після публікації, більше на вихідних. Лайки й збереження — з фактичних рядків.</summary>
    private void AddDailyStats(Recipe recipe, double popularity, List<DateTimeOffset> likes, List<(Guid UserId, DateTimeOffset At)> saves)
    {
        var likesByDay = likes.CountBy(KyivTime.DateOf).ToDictionary();
        var savesByDay = saves.GroupBy(s => KyivTime.DateOf(s.At)).ToDictionary(g => g.Key, g => g.Select(s => s.UserId).Distinct().Count());
        var first = KyivTime.DateOf(recipe.PublishedAt!.Value);
        var today = KyivTime.DateOf(now);

        for (var day = first; day <= today; day = day.AddDays(1))
        {
            var age = day.DayNumber - first.DayNumber;
            var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 1.5 : 1;
            var views = (4 + (popularity * 14) + (popularity * 30 * Math.Exp(-age / 3.0))) * weekend * (0.7 + (_random.NextDouble() * 0.6));
            var dayLikes = likesByDay.GetValueOrDefault(day);
            var daySaves = savesByDay.GetValueOrDefault(day);
            Add(new RecipeDailyStats(recipe.Id, day, Math.Max((int)views, dayLikes + daySaves), dayLikes, daySaves));
        }
    }

    private void AddPostAndMenuActivity()
    {
        foreach (var post in _posts.Values)
        {
            var chance = 0.3 + (_random.NextDouble() * 0.35);
            var likes = Fans(post.AuthorId, post.PublishedAt!.Value, chance).Select(f => new BlogPostLike(f.UserId, post.Id, f.At)).ToList();
            likes.ForEach(l => Add(l));
            Count(post, nameof(post.LikesCount), likes.Count);
        }

        foreach (var menu in _menus.Values)
        {
            var chance = 0.3 + (_random.NextDouble() * 0.35);
            var likes = Fans(menu.AuthorId, menu.PublishedAt!.Value, chance).Select(f => new MenuSetLike(f.UserId, menu.Id, f.At)).ToList();
            var saves = Fans(menu.AuthorId, menu.PublishedAt!.Value, chance * 0.5).Select(f => new SavedMenuSet(f.UserId, menu.Id, f.At)).ToList();
            likes.ForEach(l => Add(l));
            saves.ForEach(s => Add(s));
            Count(menu, nameof(menu.LikesCount), likes.Count);
            Count(menu, nameof(menu.SavesCount), saves.Count);
        }
    }

    private List<(Guid UserId, DateTimeOffset At)> Fans(Guid authorId, DateTimeOffset published, double chance)
        => _users.Where(u => u.Value.Id != authorId && _random.NextDouble() < chance)
            .Select(u => (u.Value.Id, Fresh(Later(published, _joined[u.Key]))))
            .ToList();

    // ---------- Допоміжне ----------

    private void Add(object row, DateTimeOffset? createdAt = null)
    {
        _graph.Rows.Add(row);
        if (createdAt is { } date)
        {
            _graph.CreatedAt[row] = date;
        }
    }

    private void Count(object entity, string property, object value) => _graph.Counters.Add((entity, property, value));

    private Recipe RecipeOf(string key) => _recipes.TryGetValue(key, out var recipe)
        ? recipe
        : throw new InvalidOperationException($"Демо-дані: немає рецепта «{key}».");

    private List<Guid> TagIds(string[] names) => names.Select(name => Find(dictionaries.Tags, t => t.Name, name, "тег").Id).ToList();

    private string NextSlug(string title, string fallback)
    {
        var slug = ContentSlug.Pick(ContentSlug.CreateBase(title, fallback), _slugs);
        _slugs.Add(slug);
        return slug;
    }

    private static T Find<T>(IEnumerable<T> items, Func<T, string> name, string wanted, string what)
        => items.FirstOrDefault(i => name(i) == wanted)
            ?? throw new InvalidOperationException($"Демо-дані: не знайдено {what} «{wanted}» у довіднику.");

    /// <summary>N днів тому, вдень за Києвом; для сьогодні — не пізніше ніж пів години тому.</summary>
    private DateTimeOffset At(int daysAgo)
    {
        var day = KyivTime.StartOf(KyivTime.DateOf(now).AddDays(-daysAgo));
        return Earlier(day.AddHours(9).AddMinutes(_random.Next(0, 12 * 60)), now.AddMinutes(-30));
    }

    /// <summary>Третина активності — за останній тиждень, щоб «Популярне» не було порожнім.</summary>
    private DateTimeOffset Fresh(DateTimeOffset from)
        => Between(_random.NextDouble() < 0.33 ? Later(from, now.AddDays(-6)) : from, now);

    private DateTimeOffset Between(DateTimeOffset from, DateTimeOffset to)
        => from >= to ? to : from.AddSeconds(Math.Floor(_random.NextDouble() * (to - from).TotalSeconds));

    private static DateTimeOffset Later(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;

    private static DateTimeOffset Earlier(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;
}
