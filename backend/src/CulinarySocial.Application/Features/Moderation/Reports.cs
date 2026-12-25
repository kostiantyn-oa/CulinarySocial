using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Moderation;

// ---------- Поскаржитися ----------

/// <summary>POST /api/reports — будь-який авторизований; на один об'єкт — один раз.</summary>
public sealed record CreateReportCommand(ModerationTargetType TargetType, Guid TargetId, ReportReason Reason, string? Comment) : IRequest;

public sealed class CreateReportCommandValidator : AbstractValidator<CreateReportCommand>
{
    public CreateReportCommandValidator()
    {
        RuleFor(x => x.TargetType).IsInEnum();
        RuleFor(x => x.Reason).IsInEnum();
        RuleFor(x => x.Comment)
            .Must((command, c) => command.Reason != ReportReason.Other || !string.IsNullOrWhiteSpace(c)).WithMessage("Поясніть, що не так.")
            .MaximumLength(ModerationConstraints.CommentMaxLength).WithMessage($"Не більше {ModerationConstraints.CommentMaxLength} символів.");
    }
}

internal sealed class CreateReportCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, ModeratedItems items, Moderator moderator, RecipeCounters counters, TimeProvider timeProvider)
    : IRequestHandler<CreateReportCommand>
{
    public async Task Handle(CreateReportCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (type, id) = (request.TargetType, request.TargetId);
        if (await items.GetPublicAuthorAsync(type, id, cancellationToken) == me)
        {
            throw new ForbiddenAccessException("Скаржитися на себе не можна.");
        }
        if (await db.Reports.AnyAsync(r => r.ReporterId == me && r.TargetType == type && r.TargetId == id, cancellationToken))
        {
            throw new ConflictException("Ви вже надсилали скаргу. Модератор її розгляне.");
        }

        db.Reports.Add(new Report(me, type, id, request.Reason, request.Comment, timeProvider.GetUtcNow()));
        await db.SaveChangesAsync(cancellationToken);
        await AutoHideAsync(type, id, cancellationToken);
    }

    /// <summary>
    /// П'ята скарга ховає контент до рішення модератора. Рахуємо після збереження: дві одночасні скарги бачать одна одну.
    /// Профіль не ховається — інакше п'ятеро людей могли б прибрати з сайту будь-кого; він лише піднімається в черзі.
    /// </summary>
    private async Task AutoHideAsync(ModerationTargetType type, Guid id, CancellationToken cancellationToken)
    {
        if (type == ModerationTargetType.User
            || await db.Reports.CountAsync(r => r.TargetType == type && r.TargetId == id && r.Status == ReportStatus.Pending, cancellationToken) < ModerationConstraints.AutoHideReports)
        {
            return;
        }

        var content = await items.LoadForActionAsync(type, id, withContent: false, cancellationToken);
        if (content.IsHidden || content.IsDeleted)
        {
            return;
        }
        moderator.Hide(content, Moderator.AutoHideReason, automatic: true);
        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshRatingAsync(content, cancellationToken);
    }
}

internal static class ModeratedRating
{
    /// <summary>Прихований або видалений відгук більше не впливає на рейтинг рецепта, повернутий — знову впливає.</summary>
    public static Task RefreshRatingAsync(this RecipeCounters counters, ModeratedContent content, CancellationToken cancellationToken)
        => content.Entity is Review review ? counters.RefreshRatingAsync(review.RecipeId, cancellationToken) : Task.CompletedTask;
}

// ---------- Черга ----------

public sealed record ReportReasonCountDto(ReportReason Reason, int Count);

public sealed record ReportDto(AuthorSummaryDto? Reporter, ReportReason Reason, string? Comment, DateTimeOffset CreatedAt);

/// <summary>Усі скарги на один об'єкт — один запис із лічильником (специфікація).</summary>
/// <param name="Warnings">Скільки попереджень і блокувань автор уже мав</param>
/// <param name="CanModerate">false — власний контент модератора</param>
/// <param name="CanSanction">false — автор теж модератор або акаунт видалено</param>
public sealed record ReportGroupDto(
    ModeratedItemDto Item, int Count, DateTimeOffset FirstAt, IReadOnlyList<ReportReasonCountDto> Reasons, IReadOnlyList<ReportDto> Reports,
    int Warnings, bool CanModerate, bool CanSanction);

/// <summary>GET /api/moderation/reports — де скарг більше, ті вгорі; за рівної кількості — давніші першими.</summary>
public sealed record GetReportsQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<PagedResult<ReportGroupDto>>;

public sealed class GetReportsQueryValidator : AbstractValidator<GetReportsQuery>
{
    public GetReportsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetReportsQueryHandler(IApplicationDbContext db, ModeratedItems items, Moderator moderator, RecipeCardLoader loader)
    : IRequestHandler<GetReportsQuery, PagedResult<ReportGroupDto>>
{
    public async Task<PagedResult<ReportGroupDto>> Handle(GetReportsQuery request, CancellationToken cancellationToken)
    {
        var pending = db.Reports.AsNoTracking().Where(r => r.Status == ReportStatus.Pending);
        var groups = pending
            .GroupBy(r => new { r.TargetType, r.TargetId })
            .Select(g => new { g.Key.TargetType, g.Key.TargetId, Count = g.Count(), FirstAt = g.Min(r => r.CreatedAt) });

        var total = await groups.CountAsync(cancellationToken);
        var page = await groups
            .OrderByDescending(g => g.Count).ThenBy(g => g.FirstAt).ThenBy(g => g.TargetId)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        // Id — Guid v7, збіг між типами неможливий, тож вибірки за самим TargetId досить
        var ids = page.Select(g => g.TargetId).ToList();
        var reports = (await pending.Where(r => ids.Contains(r.TargetId)).OrderByDescending(r => r.CreatedAt).ToListAsync(cancellationToken))
            .ToLookup(r => r.TargetId);
        var cards = await items.LoadAsync(page.Select(g => (g.TargetType, g.TargetId)), cancellationToken);
        var reporters = await loader.LoadActiveAuthorsAsync(reports.SelectMany(g => g).Select(r => r.ReporterId).Distinct().ToList(), cancellationToken);

        var authorIds = cards.Values.Select(c => c.Author?.Id).OfType<Guid>().Distinct().ToList();
        var authors = (await db.Users.AsNoTracking().Include(u => u.Roles).Where(u => authorIds.Contains(u.Id)).ToListAsync(cancellationToken)).ToDictionary(u => u.Id);
        var sanctions = (await db.UserSanctions.AsNoTracking().Where(s => authorIds.Contains(s.UserId))
            .GroupBy(s => s.UserId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(cancellationToken)).ToDictionary(x => x.Key, x => x.Count);

        var result = page
            .Where(g => cards.ContainsKey((g.TargetType, g.TargetId)))
            .Select(g =>
            {
                var card = cards[(g.TargetType, g.TargetId)];
                var author = card.Author is { } a ? authors.GetValueOrDefault(a.Id) : null;
                return new ReportGroupDto(
                    card, g.Count, g.FirstAt,
                    reports[g.TargetId].CountBy(r => r.Reason).OrderByDescending(x => x.Value).Select(x => new ReportReasonCountDto(x.Key, x.Value)).ToList(),
                    reports[g.TargetId].Select(r => new ReportDto(reporters.GetValueOrDefault(r.ReporterId), r.Reason, r.Comment, r.CreatedAt)).ToList(),
                    author is null ? 0 : sanctions.GetValueOrDefault(author.Id),
                    author is null || moderator.CanModerate(author.Id),
                    author is not null && moderator.CanSanction(author));
            })
            .ToList();
        return new PagedResult<ReportGroupDto>(result, request.Page, request.PageSize, total);
    }
}

// ---------- Рішення ----------

public enum ModerationDecision
{
    /// <summary>Порушення немає: скарги закрито, автоматично приховане повернуто</summary>
    Reject,
    Hide,
    Delete,
    /// <summary>Контент лишити, покарати лише автора</summary>
    SanctionOnly,
}

/// <summary>
/// POST /api/moderation/reports/{targetType}/{targetId}/resolve. Діє й без скарг: модератор, який сам натрапив
/// на порушення, приховує його одразу — усі рішення, крім «відхилити», тоді так само потрапляють у журнал.
/// </summary>
/// <param name="Sanction">Необов'язкова санкція разом із приховуванням або видаленням</param>
public sealed record ResolveReportsCommand(
    ModerationTargetType TargetType, Guid TargetId, ModerationDecision Decision, string? Reason, SanctionInput? Sanction) : IRequest;

public sealed class ResolveReportsCommandValidator : AbstractValidator<ResolveReportsCommand>
{
    public ResolveReportsCommandValidator()
    {
        RuleFor(x => x.TargetType).IsInEnum();
        RuleFor(x => x.Decision).IsInEnum();
        RuleFor(x => x.Reason).ValidReason(x => x.Decision != ModerationDecision.Reject);
        RuleFor(x => x.Sanction).NotNull().When(x => x.Decision == ModerationDecision.SanctionOnly).WithMessage("Оберіть санкцію.");
        RuleFor(x => x.Sanction).Null().When(x => x.Decision == ModerationDecision.Reject).WithMessage("Якщо порушення немає, карати автора немає за що.");
        RuleFor(x => x.Sanction!).SetValidator(new SanctionInputValidator()).When(x => x.Sanction is not null);
    }
}

internal static class ModerationRules
{
    public static void ValidReason<T>(this IRuleBuilder<T, string?> rule, Func<T, bool>? required = null)
        => rule
            .Must((command, reason) => !string.IsNullOrWhiteSpace(reason) || required?.Invoke(command) == false).WithMessage("Вкажіть причину: її побачить користувач.")
            .MaximumLength(ModerationConstraints.ReasonMaxLength).WithMessage($"Не більше {ModerationConstraints.ReasonMaxLength} символів.");
}

internal sealed class ResolveReportsCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, ModeratedItems items, Moderator moderator, RecipeCounters counters)
    : IRequestHandler<ResolveReportsCommand>
{
    public async Task Handle(ResolveReportsCommand request, CancellationToken cancellationToken)
    {
        _ = currentUser.UserId ?? throw new UnauthorizedException();
        var (type, id, decision, reason) = (request.TargetType, request.TargetId, request.Decision, request.Reason?.Trim() ?? string.Empty);
        var keepsContent = decision is ModerationDecision.Reject or ModerationDecision.SanctionOnly;

        var content = await items.LoadForActionAsync(type, id, withContent: keepsContent, cancellationToken);
        if (!moderator.CanModerate(content.AuthorId))
        {
            throw new ForbiddenAccessException("Скарги на ваш контент має розглянути інший модератор.");
        }

        var reports = await db.Reports.Where(r => r.TargetType == type && r.TargetId == id && r.Status == ReportStatus.Pending).ToListAsync(cancellationToken);
        if (reports.Count == 0 && decision == ModerationDecision.Reject)
        {
            throw new ConflictException("Скарги на цей об'єкт уже розглянуто.");
        }

        switch (decision)
        {
            case ModerationDecision.Hide:
                // Автоматично приховане (є скарги) модератор підтверджує; приховане раніше іншим модератором — уже вирішено
                if (content.IsHidden && reports.Count == 0)
                {
                    throw new ConflictException("Уже приховано.");
                }
                moderator.Hide(content, reason);
                break;
            case ModerationDecision.Delete:
                await moderator.DeleteAsync(content, reason, cancellationToken);
                break;
            default:
                // Прихованим зі скаргами на розгляді контент буває лише автоматично, тож повертаємо його
                if (content.IsHidden && !content.IsDeleted && reports.Count > 0)
                {
                    moderator.Restore(content, null, action: null);
                }
                if (decision == ModerationDecision.Reject)
                {
                    moderator.Log(content, ModerationActionType.ReportsRejected, reason);
                }
                break;
        }

        if (request.Sanction is { } sanction)
        {
            var author = await db.Users.Include(u => u.Roles).FirstAsync(u => u.Id == content.AuthorId, cancellationToken);
            await moderator.SanctionAsync(author, sanction, reason, cancellationToken);
        }

        reports.ForEach(r => r.Close(decision == ModerationDecision.Reject ? ReportStatus.Rejected : ReportStatus.Resolved));
        if (decision == ModerationDecision.Delete)
        {
            // Прохання про повторну перевірку видаленого вже ні про що
            var appeals = await db.ContentAppeals.Where(a => a.TargetType == type && a.TargetId == id && a.Status == AppealStatus.Pending).ToListAsync(cancellationToken);
            appeals.ForEach(a => a.Close(AppealStatus.Rejected));
        }

        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshRatingAsync(content, cancellationToken);
    }
}
