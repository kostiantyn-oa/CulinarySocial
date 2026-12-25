using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Security;
using CulinarySocial.Application.Common.Text;
using CulinarySocial.Application.Features.Collections;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.LikeRecipe;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Notifications;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Menus;

public sealed record SaveMenuSection(string? Title, IReadOnlyList<Guid> RecipeIds);

/// <summary>Дані конструктора — однакові для створення, збереження й автозбереження.</summary>
public sealed record SaveMenuRequest(
    string Title, string? Description, Guid? CoverId, MenuLayout Layout,
    IReadOnlyList<SaveMenuSection> Sections, IReadOnlyList<Guid> TagIds);

public sealed class SaveMenuRequestValidator : AbstractValidator<SaveMenuRequest>
{
    public SaveMenuRequestValidator()
    {
        RuleFor(x => x.Title)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Вкажіть назву сету.")
            .MaximumLength(MenuConstraints.TitleMaxLength).WithMessage($"Не більше {MenuConstraints.TitleMaxLength} символів.");
        RuleFor(x => x.Description).MaximumLength(MenuConstraints.DescriptionMaxLength)
            .WithMessage($"Не більше {MenuConstraints.DescriptionMaxLength} символів.");
        RuleFor(x => x.Layout).IsInEnum();
        RuleFor(x => x.TagIds).NotNull().Must(t => t.Distinct().Count() <= MenuConstraints.MaxTags)
            .WithMessage($"Не більше {MenuConstraints.MaxTags} тегів.");
        RuleFor(x => x.Sections).NotNull()
            .Must(s => s.Count <= MenuConstraints.MaxSections).WithMessage($"Не більше {MenuConstraints.MaxSections} секцій.")
            .Must(s => s.Sum(x => x.RecipeIds.Count) <= MenuConstraints.MaxItems).WithMessage($"Не більше {MenuConstraints.MaxItems} рецептів у сеті.")
            .Must(s => s.All(x => x.RecipeIds.Distinct().Count() == x.RecipeIds.Count)).WithMessage("У секції той самий рецепт двічі.")
            .Must(s => s.All(x => (x.Title?.Trim().Length ?? 0) <= MenuConstraints.SectionTitleMaxLength))
            .WithMessage($"Назва секції — не більше {MenuConstraints.SectionTitleMaxLength} символів.");
    }
}

/// <summary>Застосовує дані конструктора: перевіряє обкладинку, теги й рецепти, оновлює адресу.</summary>
internal sealed class MenuWriter(IApplicationDbContext db)
{
    private const string SlugFallback = "menu";

    public async Task ApplyAsync(MenuSet menu, SaveMenuRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var failures = new List<ValidationFailure>();
        if (request.CoverId is { } coverId && !await db.MediaFiles.AnyAsync(m => m.Id == coverId && m.OwnerId == userId, cancellationToken))
        {
            failures.Add(new ValidationFailure("Menu.CoverId", "Обкладинку не знайдено. Завантажте її ще раз."));
        }
        var tagIds = request.TagIds.Distinct().ToList();
        if (tagIds.Count > 0 && await db.Tags.CountAsync(t => tagIds.Contains(t.Id), cancellationToken) != tagIds.Count)
        {
            failures.Add(new ValidationFailure("Menu.TagIds", "Невідомий тег."));
        }

        // Рецепти — свої чи чужі, але опубліковані. Ті, що вже були в сеті, лишаються: автор рецепта міг його тимчасово приховати
        var current = menu.RecipeIds.ToHashSet();
        var added = request.Sections.SelectMany(s => s.RecipeIds).Distinct().Where(id => !current.Contains(id)).ToList();
        if (added.Count > 0 && await PublicRecipes.Query(db).CountAsync(r => added.Contains(r.Id), cancellationToken) != added.Count)
        {
            failures.Add(new ValidationFailure("Menu.Sections", "Один із доданих рецептів уже недоступний. Приберіть його й додайте інший."));
        }
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        menu.Update(
            request.Title, request.Description, request.CoverId, request.Layout,
            request.Sections.Select(s => new MenuSectionInput(s.Title, s.RecipeIds)).ToList(), tagIds);

        var baseSlug = ContentSlug.CreateBase(menu.Title, SlugFallback);
        if (!menu.WasEverPublished && !ContentSlug.Matches(menu.Slug, baseSlug))
        {
            menu.ChangeSlug(await GenerateSlugAsync(baseSlug, menu.Id, cancellationToken));
        }
    }

    private async Task<string> GenerateSlugAsync(string baseSlug, Guid menuId, CancellationToken cancellationToken)
    {
        var prefix = baseSlug + "-";
        // IgnoreQueryFilters: м'яко видалені сети теж тримають свій slug (унікальний індекс)
        var taken = await db.MenuSets.IgnoreQueryFilters()
            .Where(m => m.Id != menuId && (m.Slug == baseSlug || m.Slug.StartsWith(prefix)))
            .Select(m => m.Slug)
            .ToListAsync(cancellationToken);
        return ContentSlug.Pick(baseSlug, taken.ToHashSet());
    }
}

// ---------- Створити, зберегти, опублікувати, видалити ----------

/// <summary>POST /api/menus — нова чернетка (лише кухар).</summary>
public sealed record CreateMenuCommand(SaveMenuRequest Menu) : IRequest<MenuSetEditorDto>;

public sealed class CreateMenuCommandValidator : AbstractValidator<CreateMenuCommand>
{
    public CreateMenuCommandValidator() => RuleFor(x => x.Menu).NotNull().SetValidator(new SaveMenuRequestValidator());
}

internal sealed class CreateMenuCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, MenuWriter writer, MenuReader reader)
    : IRequestHandler<CreateMenuCommand, MenuSetEditorDto>
{
    public async Task<MenuSetEditorDto> Handle(CreateMenuCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var menu = MenuSet.CreateDraft(me, request.Menu.Title, slug: string.Empty); // справжню адресу дасть writer
        await writer.ApplyAsync(menu, request.Menu, me, cancellationToken);
        db.MenuSets.Add(menu);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.ToEditorDtoAsync(menu, cancellationToken);
    }
}

/// <summary>PUT /api/menus/{id} — збереження й автозбереження чернетки.</summary>
public sealed record UpdateMenuCommand(Guid Id, SaveMenuRequest Menu) : IRequest<MenuSetEditorDto>;

public sealed class UpdateMenuCommandValidator : AbstractValidator<UpdateMenuCommand>
{
    public UpdateMenuCommandValidator() => RuleFor(x => x.Menu).NotNull().SetValidator(new SaveMenuRequestValidator());
}

internal sealed class UpdateMenuCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, MenuWriter writer, MenuReader reader)
    : IRequestHandler<UpdateMenuCommand, MenuSetEditorDto>
{
    public async Task<MenuSetEditorDto> Handle(UpdateMenuCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var menu = await reader.LoadOwnedAsync(request.Id, me, cancellationToken);
        await writer.ApplyAsync(menu, request.Menu, me, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.ToEditorDtoAsync(menu, cancellationToken);
    }
}

/// <summary>POST /api/menus/{id}/publish</summary>
public sealed record PublishMenuCommand(Guid Id) : IRequest<MenuSetEditorDto>;

internal sealed class PublishMenuCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, MenuReader reader, TimeProvider timeProvider, Notifier notifier)
    : IRequestHandler<PublishMenuCommand, MenuSetEditorDto>
{
    public async Task<MenuSetEditorDto> Handle(PublishMenuCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var menu = await reader.LoadOwnedAsync(request.Id, me, cancellationToken);
        await EmailConfirmationGuard.EnsureConfirmedAsync(db, me, "Підтвердьте email, щоб публікувати сети меню.", cancellationToken);
        var isFirstPublication = !menu.WasEverPublished;
        menu.Publish(timeProvider.GetUtcNow());
        if (isFirstPublication)
        {
            await notifier.PublishedAsync(NotificationType.NewMenuSet, menu.Id, me, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
        return await reader.ToEditorDtoAsync(menu, cancellationToken);
    }
}

/// <summary>DELETE /api/menus/{id} — м'яко, лише автор.</summary>
public sealed record DeleteMenuCommand(Guid Id) : IRequest;

internal sealed class DeleteMenuCommandHandler(IApplicationDbContext db, ICurrentUser currentUser) : IRequestHandler<DeleteMenuCommand>
{
    public async Task Handle(DeleteMenuCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        // без секцій: вони лишаються, видалення м'яке
        var menu = await db.MenuSets.FirstOrDefaultAsync(m => m.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("Сет меню не знайдено.");
        if (!menu.IsOwnedBy(me))
        {
            throw new ForbiddenAccessException("Видалити сет меню може лише його автор.");
        }
        db.MenuSets.Remove(menu); // interceptor → DeletedAt
        await db.SaveChangesAsync(cancellationToken);
    }
}

// ---------- Лайк і збереження ----------

/// <summary>POST / DELETE /api/menus/{id}/like — ідемпотентно.</summary>
public sealed record SetMenuLikeCommand(Guid MenuId, bool IsLiked) : IRequest<LikeStateDto>;

/// <summary>POST / DELETE /api/menus/{id}/save — ідемпотентно; збережені — у «Моїх колекціях».</summary>
public sealed record SetMenuSavedCommand(Guid MenuId, bool IsSaved) : IRequest<SaveStateDto>;

internal sealed class MenuReactionsHandler(IApplicationDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<SetMenuLikeCommand, LikeStateDto>, IRequestHandler<SetMenuSavedCommand, SaveStateDto>
{
    public async Task<LikeStateDto> Handle(SetMenuLikeCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (menuId, _) = await PublicMenus.GetAsync(db, request.MenuId, cancellationToken);
        var like = await db.MenuSetLikes.FirstOrDefaultAsync(l => l.UserId == me && l.MenuSetId == menuId, cancellationToken);
        if (request.IsLiked && like is null)
        {
            db.MenuSetLikes.Add(new MenuSetLike(me, menuId, timeProvider.GetUtcNow()));
        }
        else if (!request.IsLiked && like is not null)
        {
            db.MenuSetLikes.Remove(like);
        }
        await db.SaveChangesAsync(cancellationToken);
        await MenuCounters.RefreshAsync(db, [menuId], cancellationToken);
        return new LikeStateDto(request.IsLiked, await db.MenuSets.AsNoTracking().Where(m => m.Id == menuId).Select(m => m.LikesCount).FirstAsync(cancellationToken));
    }

    public async Task<SaveStateDto> Handle(SetMenuSavedCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (menuId, _) = await PublicMenus.GetAsync(db, request.MenuId, cancellationToken);
        var saved = await db.SavedMenuSets.FirstOrDefaultAsync(s => s.UserId == me && s.MenuSetId == menuId, cancellationToken);
        if (request.IsSaved && saved is null)
        {
            db.SavedMenuSets.Add(new SavedMenuSet(me, menuId, timeProvider.GetUtcNow()));
        }
        else if (!request.IsSaved && saved is not null)
        {
            db.SavedMenuSets.Remove(saved);
        }
        await db.SaveChangesAsync(cancellationToken);
        await MenuCounters.RefreshAsync(db, [menuId], cancellationToken);
        return new SaveStateDto(request.IsSaved, await db.MenuSets.AsNoTracking().Where(m => m.Id == menuId).Select(m => m.SavesCount).FirstAsync(cancellationToken));
    }
}

/// <summary>Лічильники перераховуються від фактичних рядків, а не «+1/−1» — як у рецептів.</summary>
internal static class MenuCounters
{
    public static async Task RefreshAsync(IApplicationDbContext db, IReadOnlyCollection<Guid> menuIds, CancellationToken cancellationToken)
    {
        if (menuIds.Count == 0)
        {
            return;
        }
        var ids = menuIds.Distinct().ToList();
        await db.MenuSets.Where(m => ids.Contains(m.Id))
            .ExecuteUpdateAsync(s => s
                .SetProperty(m => m.LikesCount, m => db.MenuSetLikes.Count(l => l.MenuSetId == m.Id))
                .SetProperty(m => m.SavesCount, m => db.SavedMenuSets.Count(x => x.MenuSetId == m.Id)), cancellationToken);
    }
}
