using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Notifications;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Moderation;

// ---------- Автор ----------

/// <summary>Чому мій запис приховано й чи можна попросити про повторну перевірку.</summary>
/// <param name="ReportsPending">Приховано автоматично, модератор ще не вирішив — просити зарано</param>
/// <param name="LastRejection">Відповідь модератора на попереднє прохання</param>
public sealed record HiddenContentDto(string? Reason, DateTimeOffset? HiddenAt, bool ReportsPending, bool AppealPending, string? LastRejection)
{
    public bool CanAppeal => !ReportsPending && !AppealPending;
}

/// <summary>GET /api/appeals/{type}/{id} — лише автор прихованого запису.</summary>
public sealed record GetHiddenContentQuery(ModerationTargetType TargetType, Guid TargetId) : IRequest<HiddenContentDto>;

/// <summary>POST /api/appeals/{type}/{id} — «Надіслати на повторну перевірку».</summary>
public sealed record SubmitAppealCommand(ModerationTargetType TargetType, Guid TargetId, string? Message) : IRequest<HiddenContentDto>;

public sealed class SubmitAppealCommandValidator : AbstractValidator<SubmitAppealCommand>
{
    public SubmitAppealCommandValidator()
        => RuleFor(x => x.Message).MaximumLength(ModerationConstraints.CommentMaxLength).WithMessage($"Не більше {ModerationConstraints.CommentMaxLength} символів.");
}

internal sealed class AuthorAppealsHandler(IApplicationDbContext db, ICurrentUser currentUser, ModeratedItems items, TimeProvider timeProvider)
    : IRequestHandler<GetHiddenContentQuery, HiddenContentDto>, IRequestHandler<SubmitAppealCommand, HiddenContentDto>
{
    public async Task<HiddenContentDto> Handle(GetHiddenContentQuery request, CancellationToken cancellationToken)
    {
        await LoadOwnAsync(request.TargetType, request.TargetId, cancellationToken);
        return await GetStateAsync(request.TargetType, request.TargetId, cancellationToken);
    }

    public async Task<HiddenContentDto> Handle(SubmitAppealCommand request, CancellationToken cancellationToken)
    {
        var (type, id) = (request.TargetType, request.TargetId);
        var me = await LoadOwnAsync(type, id, cancellationToken);
        var state = await GetStateAsync(type, id, cancellationToken);
        if (!state.CanAppeal)
        {
            throw new ConflictException(state.AppealPending ? "Запит уже надіслано. Дочекайтеся рішення модератора." : "Модератор ще розглядає скарги.");
        }

        db.ContentAppeals.Add(new ContentAppeal(me, type, id, request.Message, timeProvider.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        return state with { AppealPending = true };
    }

    private async Task<Guid> LoadOwnAsync(ModerationTargetType type, Guid id, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        if (!ContentAppeal.Supports(type))
        {
            throw new NotFoundException("Запис не знайдено.");
        }
        var content = await items.LoadForActionAsync(type, id, withContent: false, cancellationToken);
        // чужий запис — як неіснуючий: не розкриваємо, що його приховано
        return content.AuthorId == me && content is { IsHidden: true, IsDeleted: false } ? me : throw new NotFoundException("Прихований запис не знайдено.");
    }

    private async Task<HiddenContentDto> GetStateAsync(ModerationTargetType type, Guid id, CancellationToken cancellationToken)
    {
        var hidden = await db.ModerationActions.AsNoTracking()
            .Where(a => a.TargetType == type && a.TargetId == id && (a.Type == ModerationActionType.ContentHidden || a.Type == ModerationActionType.AutoHidden))
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);
        var rejected = await db.ModerationActions.AsNoTracking()
            .Where(a => a.TargetType == type && a.TargetId == id && a.Type == ModerationActionType.AppealRejected)
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return new HiddenContentDto(
            hidden?.Reason,
            hidden?.CreatedAt,
            await db.Reports.AnyAsync(r => r.TargetType == type && r.TargetId == id && r.Status == ReportStatus.Pending, cancellationToken),
            await db.ContentAppeals.AnyAsync(a => a.TargetType == type && a.TargetId == id && a.Status == AppealStatus.Pending, cancellationToken),
            rejected?.CreatedAt >= hidden?.CreatedAt ? rejected?.Reason : null);
    }
}

// ---------- Модератор ----------

public sealed record AppealDto(Guid Id, ModeratedItemDto Item, string? Message, string? HiddenReason, DateTimeOffset CreatedAt, bool CanModerate);

/// <summary>GET /api/moderation/appeals — давніші першими.</summary>
public sealed record GetAppealsQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResult<AppealDto>>;

public sealed class GetAppealsQueryValidator : AbstractValidator<GetAppealsQuery>
{
    public GetAppealsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

/// <summary>POST /api/moderation/appeals/{id}/approve — повернути на сайт.</summary>
public sealed record ApproveAppealCommand(Guid Id) : IRequest;

/// <summary>POST /api/moderation/appeals/{id}/reject — лишити прихованим; пояснення обов'язкове.</summary>
public sealed record RejectAppealCommand(Guid Id, string? Reason) : IRequest;

public sealed class RejectAppealCommandValidator : AbstractValidator<RejectAppealCommand>
{
    public RejectAppealCommandValidator() => RuleFor(x => x.Reason).ValidReason();
}

/// <summary>POST /api/moderation/content/{type}/{id}/restore — з журналу: передумали або помилилися.</summary>
public sealed record RestoreContentCommand(ModerationTargetType TargetType, Guid TargetId, string? Reason) : IRequest;

public sealed class RestoreContentCommandValidator : AbstractValidator<RestoreContentCommand>
{
    public RestoreContentCommandValidator() => RuleFor(x => x.Reason).ValidReason(_ => false);
}

internal sealed class AppealsModerationHandler(
    IApplicationDbContext db, ModeratedItems items, Moderator moderator, Notifications.Notifier notifier, RecipeCounters counters)
    : IRequestHandler<GetAppealsQuery, PagedResult<AppealDto>>, IRequestHandler<ApproveAppealCommand>, IRequestHandler<RejectAppealCommand>, IRequestHandler<RestoreContentCommand>
{
    public async Task<PagedResult<AppealDto>> Handle(GetAppealsQuery request, CancellationToken cancellationToken)
    {
        var query = db.ContentAppeals.AsNoTracking().Where(a => a.Status == AppealStatus.Pending);
        var total = await query.CountAsync(cancellationToken);
        var page = await query.OrderBy(a => a.CreatedAt).ThenBy(a => a.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var cards = await items.LoadAsync(page.Select(a => (a.TargetType, a.TargetId)), cancellationToken);
        var ids = page.Select(a => a.TargetId).ToList();
        var reasons = (await db.ModerationActions.AsNoTracking()
                .Where(a => ids.Contains(a.TargetId) && a.Type == ModerationActionType.ContentHidden)
                .Select(a => new { a.TargetId, a.CreatedAt, a.Reason }).ToListAsync(cancellationToken))
            .GroupBy(a => a.TargetId).ToDictionary(g => g.Key, g => g.MaxBy(a => a.CreatedAt)!.Reason);

        var result = page
            .Where(a => cards.ContainsKey((a.TargetType, a.TargetId)))
            .Select(a => new AppealDto(
                a.Id, cards[(a.TargetType, a.TargetId)], a.Message, reasons.GetValueOrDefault(a.TargetId), a.CreatedAt, moderator.CanModerate(a.UserId)))
            .ToList();
        return new PagedResult<AppealDto>(result, request.Page, request.PageSize, total);
    }

    public async Task Handle(ApproveAppealCommand request, CancellationToken cancellationToken)
    {
        var (appeal, content) = await LoadAppealAsync(request.Id, cancellationToken);
        moderator.Restore(content, null); // видалене автором — 409, такий запит можна лише відхилити
        appeal.Close(AppealStatus.Approved);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task Handle(RejectAppealCommand request, CancellationToken cancellationToken)
    {
        var (appeal, content) = await LoadAppealAsync(request.Id, cancellationToken);
        appeal.Close(AppealStatus.Rejected);
        moderator.Log(content, ModerationActionType.AppealRejected, request.Reason);
        notifier.ContentModerated(NotificationType.AppealRejected, content.AuthorId, content.Entity, request.Reason);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task Handle(RestoreContentCommand request, CancellationToken cancellationToken)
    {
        var (type, id) = (request.TargetType, request.TargetId);
        var content = await items.LoadForActionAsync(type, id, withContent: true, cancellationToken);
        EnsureCanModerate(content);
        if (!content.IsHidden)
        {
            throw new ConflictException("Запис уже видно на сайті.");
        }

        moderator.Restore(content, request.Reason);
        // Разом із рішенням закриваються й відкриті скарги та прохання автора
        (await db.Reports.Where(r => r.TargetType == type && r.TargetId == id && r.Status == ReportStatus.Pending).ToListAsync(cancellationToken))
            .ForEach(r => r.Close(ReportStatus.Rejected));
        (await db.ContentAppeals.Where(a => a.TargetType == type && a.TargetId == id && a.Status == AppealStatus.Pending).ToListAsync(cancellationToken))
            .ForEach(a => a.Close(AppealStatus.Approved));
        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshRatingAsync(content, cancellationToken);
    }

    private async Task<(ContentAppeal Appeal, ModeratedContent Content)> LoadAppealAsync(Guid id, CancellationToken cancellationToken)
    {
        var appeal = await db.ContentAppeals.FirstOrDefaultAsync(a => a.Id == id, cancellationToken) ?? throw new NotFoundException("Запит не знайдено.");
        if (appeal.Status != AppealStatus.Pending)
        {
            throw new ConflictException("Запит уже розглянуто.");
        }
        var content = await items.LoadForActionAsync(appeal.TargetType, appeal.TargetId, withContent: true, cancellationToken);
        EnsureCanModerate(content);
        return (appeal, content);
    }

    private void EnsureCanModerate(ModeratedContent content)
    {
        if (!moderator.CanModerate(content.AuthorId))
        {
            throw new ForbiddenAccessException("Власний контент має розглянути інший модератор.");
        }
    }
}
