using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Dictionaries;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Unit = CulinarySocial.Domain.Dictionaries.Unit;

namespace CulinarySocial.Application.Features.Admin;

/// <summary>Один формат для всіх простих довідників; Abbreviation, Group і FactorToBase — лише в одиниць, Slug — у решти.</summary>
/// <param name="UsageCount">Скільки записів посилається (разом із видаленими рецептами: вони теж тримають посилання)</param>
public sealed record AdminDictionaryItemDto(
    Guid Id, string Name, string? Slug, int SortOrder, int UsageCount, string? Abbreviation = null, UnitGroup? Group = null, decimal? FactorToBase = null);

/// <param name="SortOrder">null — у кінець списку (новий запис) або без змін</param>
public sealed record DictionaryItemInput(
    string Name, int? SortOrder = null, string? Abbreviation = null, UnitGroup? Group = null, decimal? FactorToBase = null);

/// <summary>Довідники, які веде адміністратор. Алергенів немає навмисно: їхній перелік закріплено регламентом ЄС, а коди вжито в правилах дієт.</summary>
public static class AdminDictionaryTypes
{
    public const string Units = "units";
    public const string Categories = "categories";
    public const string Cuisines = "cuisines";
    public const string Tags = "tags";
    public const string IngredientCategories = "ingredient-categories";
}

/// <summary>GET /api/admin/dictionaries/{type}</summary>
public sealed record GetAdminDictionaryQuery(string Type) : IRequest<IReadOnlyList<AdminDictionaryItemDto>>;

/// <summary>POST /api/admin/dictionaries/{type}, PUT …/{id} (Id = null — новий запис)</summary>
public sealed record SaveDictionaryItemCommand(string Type, Guid? Id, DictionaryItemInput Item) : IRequest<Guid>;

/// <summary>DELETE /api/admin/dictionaries/{type}/{id}</summary>
public sealed record DeleteDictionaryItemCommand(string Type, Guid Id) : IRequest;

public sealed class SaveDictionaryItemCommandValidator : AbstractValidator<SaveDictionaryItemCommand>
{
    public const int MaxSortOrder = 100_000;
    public const decimal MaxFactor = 100_000m;

    public SaveDictionaryItemCommandValidator()
    {
        RuleFor(x => x.Item.Name)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Вкажіть назву.")
            .MaximumLength(DictionaryConstraints.NameMaxLength).WithMessage($"Назва — не більше {DictionaryConstraints.NameMaxLength} символів.");
        RuleFor(x => x.Item.SortOrder)
            .Must(o => o is null or (>= 0 and <= MaxSortOrder)).WithMessage($"Порядок — від 0 до {MaxSortOrder}.");
        RuleFor(x => x.Item.Abbreviation)
            .Must((command, a) => command.Type != AdminDictionaryTypes.Units || a?.Trim().Length is > 0 and <= DictionaryConstraints.UnitAbbreviationMaxLength)
            .WithMessage($"Скорочення — від 1 до {DictionaryConstraints.UnitAbbreviationMaxLength} символів.");
        RuleFor(x => x.Item.Group)
            .Must((command, g) => command.Type != AdminDictionaryTypes.Units || (g is { } group && Enum.IsDefined(group))).WithMessage("Оберіть групу.");
        RuleFor(x => x.Item.FactorToBase)
            .Must((command, f) => command.Type != AdminDictionaryTypes.Units || f is > 0 and <= MaxFactor).WithMessage("Множник має бути більшим за нуль.");
    }
}

internal sealed class AdminDictionariesHandler(IApplicationDbContext db)
    : IRequestHandler<GetAdminDictionaryQuery, IReadOnlyList<AdminDictionaryItemDto>>, IRequestHandler<SaveDictionaryItemCommand, Guid>,
      IRequestHandler<DeleteDictionaryItemCommand>
{
    public async Task<IReadOnlyList<AdminDictionaryItemDto>> Handle(GetAdminDictionaryQuery request, CancellationToken cancellationToken)
    {
        var usage = await LoadUsageAsync(request.Type, cancellationToken);
        if (request.Type == AdminDictionaryTypes.Units)
        {
            return (await db.Units.AsNoTracking().OrderBy(u => u.SortOrder).ThenBy(u => u.Name).ToListAsync(cancellationToken))
                .Select(u => new AdminDictionaryItemDto(u.Id, u.Name, null, u.SortOrder, usage.GetValueOrDefault(u.Id), u.Abbreviation, u.Group, u.FactorToBase))
                .ToList();
        }

        return request.Type switch
        {
            AdminDictionaryTypes.Categories => await ListAsync(db.Categories),
            AdminDictionaryTypes.Cuisines => await ListAsync(db.Cuisines),
            AdminDictionaryTypes.Tags => await ListAsync(db.Tags),
            _ => await ListAsync(db.IngredientCategories),
        };

        async Task<IReadOnlyList<AdminDictionaryItemDto>> ListAsync<T>(DbSet<T> set) where T : DictionaryItem
            => (await set.AsNoTracking().OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ToListAsync(cancellationToken))
                .Select(x => new AdminDictionaryItemDto(x.Id, x.Name, x.Slug, x.SortOrder, usage.GetValueOrDefault(x.Id))).ToList();
    }

    public async Task<Guid> Handle(SaveDictionaryItemCommand request, CancellationToken cancellationToken)
    {
        var id = request.Type switch
        {
            AdminDictionaryTypes.Units => await SaveUnitAsync(request, cancellationToken),
            AdminDictionaryTypes.Categories => await SaveItemAsync(db.Categories, request, (n, o) => new Category(n, null, o), cancellationToken),
            AdminDictionaryTypes.Cuisines => await SaveItemAsync(db.Cuisines, request, (n, o) => new Cuisine(n, null, o), cancellationToken),
            AdminDictionaryTypes.Tags => await SaveItemAsync(db.Tags, request, (n, o) => new Tag(n, null, o), cancellationToken),
            AdminDictionaryTypes.IngredientCategories
                => await SaveItemAsync(db.IngredientCategories, request, (n, o) => new IngredientCategory(n, null, o), cancellationToken),
            _ => throw UnknownType(request.Type),
        };
        await db.SaveChangesAsync(cancellationToken);
        return id;
    }

    /// <summary>Використане не видаляємо: рецепти лишилися б без категорії чи одиниці. Виняток — теги: їх просто знімуть.</summary>
    public async Task Handle(DeleteDictionaryItemCommand request, CancellationToken cancellationToken)
    {
        var usage = (await LoadUsageAsync(request.Type, cancellationToken)).GetValueOrDefault(request.Id);
        if (usage > 0 && request.Type != AdminDictionaryTypes.Tags)
        {
            throw new ConflictException($"Видалити не можна: запис уже використано ({usage}). Його можна перейменувати.");
        }

        switch (request.Type)
        {
            case AdminDictionaryTypes.Units:
                db.Units.Remove(await FindAsync(db.Units, request.Id, cancellationToken));
                break;
            case AdminDictionaryTypes.Categories:
                db.Categories.Remove(await FindAsync(db.Categories, request.Id, cancellationToken));
                break;
            case AdminDictionaryTypes.Cuisines:
                db.Cuisines.Remove(await FindAsync(db.Cuisines, request.Id, cancellationToken));
                break;
            case AdminDictionaryTypes.Tags:
                db.Tags.Remove(await FindAsync(db.Tags, request.Id, cancellationToken));
                break;
            default:
                db.IngredientCategories.Remove(await FindAsync(db.IngredientCategories, request.Id, cancellationToken));
                break;
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Slug після перейменування не змінюється: на ньому тримаються посилання з фільтрами (?cuisine=italiiska).</summary>
    private static async Task<Guid> SaveItemAsync<T>(
        DbSet<T> set, SaveDictionaryItemCommand request, Func<string, int, T> create, CancellationToken cancellationToken)
        where T : DictionaryItem
    {
        var name = request.Item.Name.Trim();
        var lower = name.ToLowerInvariant();
        if (await set.AnyAsync(x => x.Id != request.Id && x.Name.ToLower() == lower, cancellationToken))
        {
            throw new ConflictException($"«{name}» уже є в довіднику.");
        }

        if (request.Id is { } id)
        {
            var item = await FindAsync(set, id, cancellationToken);
            item.Rename(name, item.Slug);
            item.SetSortOrder(request.Item.SortOrder ?? item.SortOrder);
            return item.Id;
        }

        var last = await set.OrderByDescending(x => x.SortOrder).Select(x => x.SortOrder).FirstOrDefaultAsync(cancellationToken);
        var created = create(name, request.Item.SortOrder ?? last + 10);
        var slug = created.Slug;
        if (await set.AnyAsync(x => x.Slug == slug, cancellationToken))
        {
            throw new ConflictException($"Запис із дуже схожою назвою вже є (адреса «{slug}» зайнята).");
        }
        set.Add(created);
        return created.Id;
    }

    private async Task<Guid> SaveUnitAsync(SaveDictionaryItemCommand request, CancellationToken cancellationToken)
    {
        var item = request.Item;
        var name = item.Name.Trim();
        var lower = name.ToLowerInvariant();
        if (await db.Units.AnyAsync(u => u.Id != request.Id && u.Name.ToLower() == lower, cancellationToken))
        {
            throw new ConflictException($"«{name}» уже є в довіднику.");
        }

        if (request.Id is not { } id)
        {
            var last = await db.Units.OrderByDescending(u => u.SortOrder).Select(u => u.SortOrder).FirstOrDefaultAsync(cancellationToken);
            var created = new Unit(name, item.Abbreviation!, item.Group!.Value, item.FactorToBase!.Value, item.SortOrder ?? last + 10);
            db.Units.Add(created);
            return created.Id;
        }

        var unit = await FindAsync(db.Units, id, cancellationToken);
        if (unit.Group != item.Group || unit.FactorToBase != item.FactorToBase)
        {
            if ((await LoadUsageAsync(AdminDictionaryTypes.Units, cancellationToken)).GetValueOrDefault(id) > 0)
            {
                throw new ConflictException("Одиницю вже вжито: якщо змінити групу чи множник, зміняться кількості в рецептах. Змінити можна лише назву, скорочення й порядок.");
            }
            unit.ChangeConversion(item.Group!.Value, item.FactorToBase!.Value);
        }
        unit.Rename(name, item.Abbreviation!, item.SortOrder ?? unit.SortOrder);
        return unit.Id;
    }

    private static async Task<T> FindAsync<T>(DbSet<T> set, Guid id, CancellationToken cancellationToken) where T : Domain.Common.Entity
        => await set.FirstOrDefaultAsync(x => x.Id == id, cancellationToken) ?? throw new NotFoundException("Запис довідника не знайдено.");

    /// <summary>
    /// Видалені рецепти теж рахуємо (IgnoreQueryFilters): рядок у БД лишився, і зовнішній ключ не дав би видалити запис.
    /// </summary>
    private async Task<Dictionary<Guid, int>> LoadUsageAsync(string type, CancellationToken cancellationToken)
    {
        var recipes = db.Recipes.IgnoreQueryFilters();
        IQueryable<Guid>[] sources = type switch
        {
            AdminDictionaryTypes.Categories => [recipes.Where(r => r.CategoryId != null).Select(r => r.CategoryId!.Value)],
            AdminDictionaryTypes.Cuisines => [recipes.Where(r => r.CuisineId != null).Select(r => r.CuisineId!.Value)],
            AdminDictionaryTypes.IngredientCategories => [db.Ingredients.Where(i => i.CategoryId != null).Select(i => i.CategoryId!.Value)],
            AdminDictionaryTypes.Tags =>
            [
                recipes.SelectMany(r => r.Tags).Select(t => t.TagId),
                db.BlogPosts.IgnoreQueryFilters().SelectMany(p => p.Tags).Select(t => t.TagId),
                db.MenuSets.IgnoreQueryFilters().SelectMany(m => m.Tags).Select(t => t.TagId),
            ],
            AdminDictionaryTypes.Units =>
            [
                db.RecipeIngredients.Where(i => i.UnitId != null).Select(i => i.UnitId!.Value),
                db.ShoppingListItems.Where(i => i.UnitId != null).Select(i => i.UnitId!.Value),
                db.RecipeAdaptations.SelectMany(a => a.Replacements).Where(r => r.UnitId != null).Select(r => r.UnitId!.Value),
            ],
            _ => throw UnknownType(type),
        };

        var usage = new Dictionary<Guid, int>();
        foreach (var source in sources)
        {
            foreach (var row in await source.GroupBy(id => id).Select(g => new { Id = g.Key, Count = g.Count() }).ToListAsync(cancellationToken))
            {
                usage[row.Id] = usage.GetValueOrDefault(row.Id) + row.Count;
            }
        }
        return usage;
    }

    private static NotFoundException UnknownType(string type) => new($"Довідника «{type}» немає або його не можна змінювати.");
}
