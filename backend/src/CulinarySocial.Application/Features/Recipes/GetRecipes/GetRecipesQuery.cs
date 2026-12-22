using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.GetRecipes;

public enum RecipeSort
{
    Relevance,
    Newest,
    Rating,
    Popular,
    Time,
}

public enum DietFilter
{
    Vegan,
    Vegetarian,
    GlutenFree,
    LactoseFree,
}

/// <summary>
/// Каталог: GET /api/recipes?q=борщ&amp;category=supy&amp;diet=Vegan&amp;withoutAllergens=milk&amp;sort=Rating&amp;page=2.
/// Списки передаються повторенням ключа (?include=id1&amp;include=id2) — так фільтри легко зберігати в URL.
/// Фільтр «Врахувати мій харчовий профіль» додається на етапі 5 разом із самим профілем.
/// </summary>
public sealed record GetRecipesQuery : IRequest<PagedResult<RecipeCardDto>>
{
    public const int MaxListItems = 10;
    public const int MaxQueryLength = 100;

    /// <summary>Текстовий пошук: назва, опис, інгредієнти; стійкий до одруківок</summary>
    public string? Q { get; init; }
    /// <summary>Slug категорії (supy, deserty…)</summary>
    public string? Category { get; init; }
    /// <summary>Slug кухні</summary>
    public string? Cuisine { get; init; }
    /// <summary>Slug тегу</summary>
    public string? Tag { get; init; }
    public Difficulty? Difficulty { get; init; }
    /// <summary>Максимальний загальний час (підготовка + приготування), хв</summary>
    public int? MaxMinutes { get; init; }
    /// <summary>Мітки дієт — усі одночасно</summary>
    public List<DietFilter> Diet { get; init; } = [];
    /// <summary>Коди алергенів, яких не має бути (gluten, milk…)</summary>
    public List<string> WithoutAllergens { get; init; } = [];
    /// <summary>Id інгредієнтів, які мають бути всі</summary>
    public List<Guid> Include { get; init; } = [];
    /// <summary>Id інгредієнтів, яких не має бути</summary>
    public List<Guid> Exclude { get; init; } = [];
    /// <summary>Мінімальний рейтинг (специфікація: «від 4»)</summary>
    public decimal? MinRating { get; init; }
    public bool VerifiedOnly { get; init; }
    public bool SignatureOnly { get; init; }
    /// <summary>@username автора («Більше від автора»)</summary>
    public string? Author { get; init; }
    /// <summary>
    /// «Врахувати мій харчовий профіль»: додає мої алергени до «без алергенів», мої дієти — до дієт,
    /// нелюбимі інгредієнти — до «не містить». Для гостя ігнорується.
    /// </summary>
    public bool UseDietProfile { get; init; }
    /// <summary>За замовчуванням: Relevance, якщо є q, інакше Newest</summary>
    public RecipeSort? Sort { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = Paging.DefaultPageSize;
}

public sealed class GetRecipesQueryValidator : AbstractValidator<GetRecipesQuery>
{
    public GetRecipesQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(GetRecipesQuery.MaxQueryLength);
        RuleFor(x => x.Difficulty).IsInEnum();
        RuleFor(x => x.MaxMinutes).InclusiveBetween(1, RecipeConstraints.MaxMinutes);
        RuleFor(x => x.MinRating).InclusiveBetween(1m, 5m);
        RuleFor(x => x.Diet).Must(d => d.Count <= 4).WithMessage("Забагато значень.");
        RuleForEach(x => x.Diet).IsInEnum();
        RuleFor(x => x.WithoutAllergens).Must(l => l.Count <= 14).WithMessage("Забагато алергенів.");
        RuleFor(x => x.Include).Must(l => l.Count <= GetRecipesQuery.MaxListItems)
            .WithMessage($"Не більше {GetRecipesQuery.MaxListItems} інгредієнтів.");
        RuleFor(x => x.Exclude).Must(l => l.Count <= GetRecipesQuery.MaxListItems)
            .WithMessage($"Не більше {GetRecipesQuery.MaxListItems} інгредієнтів.");
        RuleFor(x => x.Sort).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetRecipesQueryHandler(
    IApplicationDbContext db,
    IRecipeTextSearch textSearch,
    RecipeCardLoader loader,
    ICurrentUser currentUser)
    : IRequestHandler<GetRecipesQuery, PagedResult<RecipeCardDto>>
{
    public async Task<PagedResult<RecipeCardDto>> Handle(GetRecipesQuery request, CancellationToken cancellationToken)
    {
        if (request.UseDietProfile && currentUser.UserId is { } userId)
        {
            request = await WithDietProfileAsync(request, userId, cancellationToken);
        }

        var text = string.IsNullOrWhiteSpace(request.Q) ? null : request.Q.Trim();

        var query = ApplyFilters(
            db.Recipes.AsNoTracking()
                .Where(r => r.Status == RecipeStatus.Published)
                // рецепти видалених акаунтів зникають із сайту одразу (30 днів на відновлення)
                .Where(r => !db.Users.Any(u => u.Id == r.AuthorId && u.Status == UserStatus.Deactivated)),
            request);
        if (text is not null)
        {
            query = textSearch.Filter(query, db.Ingredients, text);
        }

        var total = await query.CountAsync(cancellationToken);

        var sort = request.Sort ?? (text is null ? RecipeSort.Newest : RecipeSort.Relevance);
        var ids = await Order(query, sort, text)
            .ThenByDescending(r => r.PublishedAt)
            .ThenBy(r => r.Id) // стабільний порядок між сторінками
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .Select(r => r.Id)
            .ToListAsync(cancellationToken);

        var items = await loader.LoadAsync(ids, cancellationToken);
        return new PagedResult<RecipeCardDto>(items, request.Page, request.PageSize, total);
    }

    /// <summary>Харчовий профіль — це ті самі фільтри каталогу, лише взяті з налаштувань користувача.</summary>
    private async Task<GetRecipesQuery> WithDietProfileAsync(GetRecipesQuery request, Guid userId, CancellationToken cancellationToken)
    {
        var allergenSlugs = await db.Allergens
            .Where(a => db.Users.Any(u => u.Id == userId && u.Allergens.Any(ua => ua.AllergenId == a.Id)))
            .Select(a => a.Slug)
            .ToListAsync(cancellationToken);
        var diets = await db.Users.Where(u => u.Id == userId).SelectMany(u => u.Diets).Select(d => d.Diet).ToListAsync(cancellationToken);
        var disliked = await db.Users.Where(u => u.Id == userId).SelectMany(u => u.DislikedIngredients).Select(i => i.IngredientId)
            .ToListAsync(cancellationToken);

        return request with
        {
            WithoutAllergens = [.. request.WithoutAllergens.Union(allergenSlugs)],
            Diet = [.. request.Diet.Union(diets.Select(d => Enum.Parse<DietFilter>(d.ToString())))],
            // «містить» має пріоритет: якщо користувач сам шукає інгредієнт, профіль його не прибирає
            Exclude = [.. request.Exclude.Union(disliked.Except(request.Include))],
        };
    }

    private IQueryable<Recipe> ApplyFilters(IQueryable<Recipe> query, GetRecipesQuery request)
    {
        if (Slug(request.Category) is { } category)
        {
            query = query.Where(r => db.Categories.Any(c => c.Id == r.CategoryId && c.Slug == category));
        }
        if (Slug(request.Cuisine) is { } cuisine)
        {
            query = query.Where(r => db.Cuisines.Any(c => c.Id == r.CuisineId && c.Slug == cuisine));
        }
        if (Slug(request.Tag) is { } tag)
        {
            query = query.Where(r => r.Tags.Any(rt => db.Tags.Any(t => t.Id == rt.TagId && t.Slug == tag)));
        }
        if (request.Difficulty is { } difficulty)
        {
            query = query.Where(r => r.Difficulty == difficulty);
        }
        if (request.MaxMinutes is { } maxMinutes)
        {
            // рецепти без вказаного часу під фільтр «до N хв» не потрапляють
            query = query.Where(r => (r.PrepMinutes != null || r.CookMinutes != null)
                && (r.PrepMinutes ?? 0) + (r.CookMinutes ?? 0) <= maxMinutes);
        }

        foreach (var diet in request.Diet.Distinct())
        {
            query = diet switch
            {
                DietFilter.Vegan => query.Where(r => r.IsVegan),
                DietFilter.Vegetarian => query.Where(r => r.IsVegetarian),
                DietFilter.GlutenFree => query.Where(r => r.IsGlutenFree),
                DietFilter.LactoseFree => query.Where(r => r.IsLactoseFree),
                _ => query,
            };
        }

        var allergens = request.WithoutAllergens.Select(a => a.Trim().ToLowerInvariant()).Where(a => a.Length > 0).Distinct().ToList();
        if (allergens.Count > 0)
        {
            // PostgreSQL: NOT ("AllergenSlugs" && @allergens) — перетин масивів, GIN-індекс
            query = query.Where(r => !r.AllergenSlugs.Any(a => allergens.Contains(a)));
        }

        foreach (var ingredientId in request.Include.Distinct())
        {
            query = query.Where(r => r.IngredientGroups.Any(g => g.Ingredients.Any(i => i.IngredientId == ingredientId)));
        }

        var excluded = request.Exclude.Distinct().ToList();
        if (excluded.Count > 0)
        {
            query = query.Where(r => !r.IngredientGroups.Any(g => g.Ingredients.Any(i => excluded.Contains(i.IngredientId))));
        }

        if (request.MinRating is { } minRating)
        {
            query = query.Where(r => r.RatingCount > 0 && r.RatingAverage >= minRating);
        }
        if (request.VerifiedOnly)
        {
            query = query.Where(r => db.UserRoles.Any(ur => ur.UserId == r.AuthorId && ur.Role == Role.Chef));
        }
        if (request.SignatureOnly)
        {
            query = query.Where(r => r.IsSignature);
        }
        if (request.Author is { } author && !string.IsNullOrWhiteSpace(author))
        {
            var userName = User.NormalizeUserName(author);
            query = query.Where(r => db.Users.Any(u => u.Id == r.AuthorId && u.UserName == userName));
        }

        return query;
    }

    private IOrderedQueryable<Recipe> Order(IQueryable<Recipe> query, RecipeSort sort, string? text) => sort switch
    {
        RecipeSort.Relevance when text is not null => textSearch.OrderByRelevance(query, text),
        RecipeSort.Rating => query.OrderByDescending(r => r.RatingAverage).ThenByDescending(r => r.RatingCount),
        // Популярність: лайки + збереження + відгуки (поки лічильники нульові, вирішує новизна)
        RecipeSort.Popular => query.OrderByDescending(r => r.LikesCount + r.SavesCount + r.RatingCount),
        // Час: рецепти без вказаного часу — в кінці
        RecipeSort.Time => query
            .OrderBy(r => r.PrepMinutes == null && r.CookMinutes == null)
            .ThenBy(r => (r.PrepMinutes ?? 0) + (r.CookMinutes ?? 0)),
        _ => query.OrderByDescending(r => r.PublishedAt),
    };

    private static string? Slug(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
}
