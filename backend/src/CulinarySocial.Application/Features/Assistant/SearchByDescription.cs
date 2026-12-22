using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Application.Features.Recipes.GetRecipes;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Assistant;

/// <summary>Фільтри каталогу (GET /api/recipes) — у браузері вони стають чипами, які можна прибрати чи змінити.</summary>
/// <param name="Unknown">Інгредієнти з опису, яких немає в довіднику</param>
public sealed record DescriptionFiltersDto(
    AssistantMeta Meta,
    string? Q,
    string? Category,
    string? Cuisine,
    string? Tag,
    Difficulty? Difficulty,
    int? MaxMinutes,
    IReadOnlyList<DietFilter> Diet,
    IReadOnlyList<string> WithoutAllergens,
    IReadOnlyList<Guid> Include,
    IReadOnlyList<Guid> Exclude,
    IReadOnlyList<string> Unknown);

/// <summary>
/// POST /api/assistant/search-by-description. ШІ лише перекладає текст на фільтри; рецепти шукає звичайний
/// SQL-запит каталогу. Тому помічник фізично не може «знайти» рецепт, якого немає на сайті.
/// </summary>
public sealed record SearchByDescriptionCommand(string Text) : IRequest<DescriptionFiltersDto>;

public sealed class SearchByDescriptionCommandValidator : AbstractValidator<SearchByDescriptionCommand>
{
    public const int MaxLength = 300;

    public SearchByDescriptionCommandValidator()
        => RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Опишіть, що хочете приготувати.")
            .MaximumLength(MaxLength).WithMessage($"Не більше {MaxLength} символів.");
}

internal sealed record DescriptionAnswer(
    string? Q, string? Category, string? Cuisine, string? Tag, string? Difficulty, decimal? MaxMinutes,
    IReadOnlyList<string?>? Diet, IReadOnlyList<string?>? WithoutAllergens, IReadOnlyList<string?>? Include, IReadOnlyList<string?>? Exclude);

/// <summary>Код і назва запису довідника.</summary>
internal sealed record NamedCode(string Code, string Name);

internal sealed class SearchByDescriptionCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, AssistantContext context, AssistantRunner runner)
    : IRequestHandler<SearchByDescriptionCommand, DescriptionFiltersDto>
{
    public async Task<DescriptionFiltersDto> Handle(SearchByDescriptionCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var text = request.Text.Trim();
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).Select(c => new NamedCode(c.Slug, c.Name)).ToListAsync(cancellationToken);
        var cuisines = await db.Cuisines.AsNoTracking().OrderBy(c => c.SortOrder).Select(c => new NamedCode(c.Slug, c.Name)).ToListAsync(cancellationToken);
        var tags = await db.Tags.AsNoTracking().OrderBy(t => t.SortOrder).Select(t => new NamedCode(t.Slug, t.Name)).ToListAsync(cancellationToken);
        var allergens = await db.Allergens.AsNoTracking().OrderBy(a => a.SortOrder).Select(a => new NamedCode(a.Slug, a.Name)).ToListAsync(cancellationToken);
        var catalog = await context.LoadCatalogAsync(cancellationToken);

        var prompt = new AiPrompt(
            AiRequestType.SearchByDescription,
            Prompts.SearchByDescription,
            AiJson.Write(new
            {
                Text = text,
                Categories = categories,
                Cuisines = cuisines,
                Tags = tags,
                Allergens = allergens,
                Products = catalog.Products.Select(p => p.Name),
            }),
            Prompts.DescriptionSchema);
        // будь-який об'єкт за схемою придатний: незрозумілий опис чесно дає порожні фільтри
        var answer = await runner.RunAsync<DescriptionAnswer>(me, prompt, text.ToLowerInvariant(), _ => true, cancellationToken);

        return DescriptionFilters.Build(answer.Meta, answer.Value, catalog, categories, cuisines, tags, allergens);
    }
}

/// <summary>Перевірка фільтрів від ШІ: невідомі коди й неможливі значення відкидаються, а не ламають пошук.</summary>
internal static class DescriptionFilters
{
    public static DescriptionFiltersDto Build(
        AssistantMeta meta, DescriptionAnswer answer, ProductCatalog catalog,
        IReadOnlyList<NamedCode> categories, IReadOnlyList<NamedCode> cuisines, IReadOnlyList<NamedCode> tags, IReadOnlyList<NamedCode> allergens)
    {
        var (include, unknownInclude) = ProductRecognizer.Match(answer.Include ?? [], catalog);
        var (exclude, unknownExclude) = ProductRecognizer.Match(answer.Exclude ?? [], catalog);
        var includeIds = include.Select(p => p.Id).Take(GetRecipesQuery.MaxListItems).ToList();
        var q = answer.Q?.Trim();

        return new DescriptionFiltersDto(
            meta,
            string.IsNullOrEmpty(q) || q.Length > GetRecipesQuery.MaxQueryLength ? null : q,
            FindCode(answer.Category, categories),
            FindCode(answer.Cuisine, cuisines),
            FindCode(answer.Tag, tags),
            ParseEnum<Difficulty>(answer.Difficulty),
            answer.MaxMinutes is >= 1 and <= RecipeConstraints.MaxMinutes ? (int)answer.MaxMinutes : null,
            (answer.Diet ?? []).Select(ParseEnum<DietFilter>).OfType<DietFilter>().Distinct().ToList(),
            (answer.WithoutAllergens ?? []).Select(a => FindCode(a, allergens)).OfType<string>().Distinct().ToList(),
            includeIds,
            exclude.Select(p => p.Id).Except(includeIds).Take(GetRecipesQuery.MaxListItems).ToList(),
            unknownInclude.Concat(unknownExclude).Distinct(StringComparer.OrdinalIgnoreCase).ToList());
    }

    /// <summary>Просимо код, але приймаємо й назву: «supy» = «Супи».</summary>
    private static string? FindCode(string? value, IReadOnlyList<NamedCode> list)
    {
        var text = value?.Trim();
        return string.IsNullOrEmpty(text)
            ? null
            : list.FirstOrDefault(x => x.Code.Equals(text, StringComparison.OrdinalIgnoreCase)
                || x.Name.Equals(text, StringComparison.OrdinalIgnoreCase))?.Code;
    }

    /// <summary>Лише назви значень: Enum.TryParse прийняв би й «7».</summary>
    private static T? ParseEnum<T>(string? value) where T : struct, Enum
        => Enum.GetNames<T>().FirstOrDefault(n => n.Equals(value?.Trim(), StringComparison.OrdinalIgnoreCase)) is { } name ? Enum.Parse<T>(name) : null;
}
