using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Shopping;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.ShoppingList;

internal static class ShoppingListRules
{
    /// <summary>Технічна межа: список віддається без пагінації</summary>
    public const int MaxItems = 300;

    public static async Task EnsureHasRoomAsync(IApplicationDbContext db, Guid userId, int adding, CancellationToken cancellationToken)
    {
        if (await db.ShoppingListItems.CountAsync(i => i.UserId == userId, cancellationToken) + adding > MaxItems)
        {
            throw new ConflictException($"У списку покупок може бути не більше {MaxItems} пунктів. Очистіть куплене.");
        }
    }

    /// <summary>Список порожній — починаємо спочатку: рецепти, з яких він був складений, уже неактуальні.</summary>
    public static async Task ClearSourcesIfEmptyAsync(IApplicationDbContext db, Guid userId, CancellationToken cancellationToken)
    {
        if (!await db.ShoppingListItems.AnyAsync(i => i.UserId == userId, cancellationToken))
        {
            db.ShoppingListSources.RemoveRange(await db.ShoppingListSources.Where(s => s.UserId == userId).ToListAsync(cancellationToken));
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}

// ---------- З рецепта ----------

/// <param name="AddedCount">Скільки інгредієнтів рецепта враховано (0 — усе позначено «вже є»)</param>
public sealed record AddRecipeToShoppingListResult(int AddedCount);

/// <summary>
/// POST /api/me/shopping-list/from-recipe. Кількості перераховуються на обрані порції й додаються
/// до наявних; повторне додавання того самого рецепта теж сумується.
/// </summary>
/// <param name="ExcludedItemIds">Рядки рецепта, позначені «вже є», — їх купувати не треба</param>
public sealed record AddRecipeToShoppingListCommand(Guid RecipeId, int Servings, IReadOnlyList<Guid> ExcludedItemIds)
    : IRequest<AddRecipeToShoppingListResult>;

public sealed class AddRecipeToShoppingListCommandValidator : AbstractValidator<AddRecipeToShoppingListCommand>
{
    public AddRecipeToShoppingListCommandValidator()
        => RuleFor(x => x.Servings).InclusiveBetween(RecipeConstraints.MinServings, RecipeConstraints.MaxServings);
}

internal sealed class AddRecipeToShoppingListCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<AddRecipeToShoppingListCommand, AddRecipeToShoppingListResult>
{
    public async Task<AddRecipeToShoppingListResult> Handle(AddRecipeToShoppingListCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken); // чернетка чи прихований — 404
        var recipe = await db.Recipes.AsNoTracking()
            .Include(r => r.IngredientGroups).ThenInclude(g => g.Ingredients)
            .FirstAsync(r => r.Id == request.RecipeId, cancellationToken);

        // Множимо без округлення: округлить ShoppingListMerger.Display уже готову суму
        var factor = QuantityScaler.Factor(recipe.Servings, request.Servings);
        var needs = recipe.IngredientGroups.OrderBy(g => g.Order)
            .SelectMany(g => g.Ingredients.OrderBy(i => i.Order))
            .Where(i => !request.ExcludedItemIds.Contains(i.Id))
            .Select(i => new ShoppingNeed(i.IngredientId, i.Amount * factor, i.UnitId))
            .ToList();
        if (needs.Count == 0)
        {
            return new AddRecipeToShoppingListResult(0);
        }

        var units = await db.Units.AsNoTracking().ToListAsync(cancellationToken);
        var current = await db.ShoppingListItems.Where(i => i.UserId == me && !i.IsChecked).ToListAsync(cancellationToken);
        var added = ShoppingListMerger.Add(me, current, needs, units);
        await ShoppingListRules.EnsureHasRoomAsync(db, me, added.Count, cancellationToken);
        db.ShoppingListItems.AddRange(added);

        var source = await db.ShoppingListSources.FirstOrDefaultAsync(s => s.UserId == me && s.RecipeId == recipe.Id, cancellationToken);
        if (source is null)
        {
            db.ShoppingListSources.Add(new ShoppingListSource(me, recipe.Id, request.Servings));
        }
        else
        {
            source.AddServings(request.Servings);
        }

        await db.SaveChangesAsync(cancellationToken);
        return new AddRecipeToShoppingListResult(needs.Count);
    }
}

// ---------- Власний пункт ----------

/// <summary>POST /api/me/shopping-list/items — вільний текст: «Серветки», «Хліб 2 шт.».</summary>
public sealed record AddShoppingListItemCommand(string Text) : IRequest<Guid>;

public sealed class AddShoppingListItemCommandValidator : AbstractValidator<AddShoppingListItemCommand>
{
    public AddShoppingListItemCommandValidator()
        => RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Напишіть, що купити.")
            .MaximumLength(ShoppingListItem.CustomTextMaxLength).WithMessage($"Не більше {ShoppingListItem.CustomTextMaxLength} символів.");
}

internal sealed class AddShoppingListItemCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<AddShoppingListItemCommand, Guid>
{
    public async Task<Guid> Handle(AddShoppingListItemCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        await ShoppingListRules.EnsureHasRoomAsync(db, me, 1, cancellationToken);
        var item = ShoppingListItem.Custom(me, request.Text);
        db.ShoppingListItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return item.Id;
    }
}

// ---------- Галочка, видалення ----------

/// <summary>PATCH /api/me/shopping-list/items/{id} — «куплено» / «не куплено».</summary>
public sealed record CheckShoppingListItemCommand(Guid Id, bool IsChecked) : IRequest;

/// <summary>DELETE /api/me/shopping-list/items/{id}</summary>
public sealed record RemoveShoppingListItemCommand(Guid Id) : IRequest;

/// <summary>DELETE /api/me/shopping-list/checked — «Очистити куплене».</summary>
public sealed record ClearCheckedItemsCommand : IRequest;

internal sealed class ShoppingListItemCommandsHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<CheckShoppingListItemCommand>,
      IRequestHandler<RemoveShoppingListItemCommand>,
      IRequestHandler<ClearCheckedItemsCommand>
{
    public async Task Handle(CheckShoppingListItemCommand request, CancellationToken cancellationToken)
    {
        var (item, _) = await LoadAsync(request.Id, cancellationToken);
        item.SetChecked(request.IsChecked);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task Handle(RemoveShoppingListItemCommand request, CancellationToken cancellationToken)
    {
        var (item, me) = await LoadAsync(request.Id, cancellationToken);
        db.ShoppingListItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        await ShoppingListRules.ClearSourcesIfEmptyAsync(db, me, cancellationToken);
    }

    public async Task Handle(ClearCheckedItemsCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        db.ShoppingListItems.RemoveRange(await db.ShoppingListItems.Where(i => i.UserId == me && i.IsChecked).ToListAsync(cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
        await ShoppingListRules.ClearSourcesIfEmptyAsync(db, me, cancellationToken);
    }

    /// <summary>Лише мій пункт; чужий — 404.</summary>
    private async Task<(ShoppingListItem Item, Guid UserId)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var item = await db.ShoppingListItems.FirstOrDefaultAsync(i => i.Id == id && i.UserId == me, cancellationToken)
            ?? throw new NotFoundException("Пункт списку не знайдено.");
        return (item, me);
    }
}
