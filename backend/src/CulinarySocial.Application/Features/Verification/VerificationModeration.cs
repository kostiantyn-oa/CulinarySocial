using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Moderation;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Verification;

/// <param name="Applicant">null — акаунт видалено, доки заявка чекала</param>
/// <param name="ModeratorName">Хто розглянув</param>
/// <param name="CanReview">false — власна заявка: її розглядає інший модератор (адміністратор може сам)</param>
public sealed record ModerationVerificationDto(
    VerificationRequestDto Request, AuthorSummaryDto? Applicant, int PublishedRecipes, string? ModeratorName, bool CanReview);

/// <summary>GET /api/moderation/verifications?status=Pending — на розгляді: старіші першими; розглянуті: новіші першими.</summary>
public sealed record GetVerificationsQuery(VerificationStatus Status = VerificationStatus.Pending, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<ModerationVerificationDto>>;

public sealed class GetVerificationsQueryValidator : AbstractValidator<GetVerificationsQuery>
{
    public GetVerificationsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetVerificationsQueryHandler(
    IApplicationDbContext db, ICurrentUser currentUser, VerificationReader reader, RecipeCardLoader loader)
    : IRequestHandler<GetVerificationsQuery, PagedResult<ModerationVerificationDto>>
{
    public async Task<PagedResult<ModerationVerificationDto>> Handle(GetVerificationsQuery request, CancellationToken cancellationToken)
    {
        var query = db.VerificationRequests.AsNoTracking().Where(r => r.Status == request.Status);
        var total = await query.CountAsync(cancellationToken);
        var ordered = request.Status == VerificationStatus.Pending ? query.OrderBy(r => r.CreatedAt) : query.OrderByDescending(r => r.ReviewedAt);
        var page = await ordered.ThenBy(r => r.Id)
            .Include(r => r.Photos)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var userIds = page.Select(r => r.UserId).Distinct().ToList();
        var applicants = await loader.LoadActiveAuthorsAsync(userIds, cancellationToken);
        var moderators = await loader.LoadAuthorsAsync(page.Select(r => r.ModeratorId).OfType<Guid>().Distinct().ToList(), cancellationToken);
        var recipes = (await db.Recipes
                .Where(r => userIds.Contains(r.AuthorId) && r.Status == RecipeStatus.Published)
                .GroupBy(r => r.AuthorId)
                .Select(g => new { AuthorId = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.AuthorId, x => x.Count);
        var dtos = await reader.ToDtosAsync(page, cancellationToken);

        var items = page.Select((r, i) => new ModerationVerificationDto(
            dtos[i],
            applicants.GetValueOrDefault(r.UserId),
            recipes.GetValueOrDefault(r.UserId),
            r.ModeratorId is { } moderatorId ? moderators.GetValueOrDefault(moderatorId)?.DisplayName : null,
            VerificationReview.CanReview(r, currentUser))).ToList();
        return new PagedResult<ModerationVerificationDto>(items, request.Page, request.PageSize, total);
    }
}

internal static class VerificationReview
{
    /// <summary>Модератор не вирішує власну заявку; адміністратор і так керує ролями, тож може.</summary>
    public static bool CanReview(VerificationRequest request, ICurrentUser currentUser)
        => request.UserId != currentUser.UserId || currentUser.IsInRole(Role.Admin);
}

// ---------- Рішення ----------

/// <summary>POST /api/moderation/verifications/{id}/approve — роль Chef і профіль кухаря.</summary>
public sealed record ApproveVerificationCommand(Guid Id, string? Comment) : IRequest;

/// <summary>POST /api/moderation/verifications/{id}/reject — причина обов'язкова.</summary>
public sealed record RejectVerificationCommand(Guid Id, string Comment) : IRequest;

public sealed class ApproveVerificationCommandValidator : AbstractValidator<ApproveVerificationCommand>
{
    public ApproveVerificationCommandValidator()
        => RuleFor(x => x.Comment).MaximumLength(VerificationConstraints.CommentMaxLength)
            .WithMessage($"Не більше {VerificationConstraints.CommentMaxLength} символів.");
}

public sealed class RejectVerificationCommandValidator : AbstractValidator<RejectVerificationCommand>
{
    public RejectVerificationCommandValidator()
        => RuleFor(x => x.Comment)
            .NotEmpty().WithMessage("Поясніть причину відмови.")
            .MaximumLength(VerificationConstraints.CommentMaxLength).WithMessage($"Не більше {VerificationConstraints.CommentMaxLength} символів.");
}

internal sealed class ReviewVerificationCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, TimeProvider timeProvider, Notifier notifier, Moderator moderator)
    : IRequestHandler<ApproveVerificationCommand>, IRequestHandler<RejectVerificationCommand>
{
    public async Task Handle(ApproveVerificationCommand request, CancellationToken cancellationToken)
    {
        var (verification, moderatorId) = await LoadAsync(request.Id, cancellationToken);
        var now = timeProvider.GetUtcNow();
        verification.Approve(moderatorId, request.Comment, now);

        var user = await db.Users.Include(u => u.Roles).FirstAsync(u => u.Id == verification.UserId, cancellationToken);
        user.AddRole(Role.Chef);
        if (!await db.ChefProfiles.AnyAsync(p => p.UserId == user.Id, cancellationToken))
        {
            db.ChefProfiles.Add(new ChefProfile(user.Id, now));
        }
        notifier.VerificationReviewed(verification);
        moderator.Log(user, ModerationActionType.VerificationApproved, request.Comment);
        await db.SaveChangesAsync(cancellationToken); // заявка, роль, профіль, сповіщення й журнал — однією транзакцією
    }

    public async Task Handle(RejectVerificationCommand request, CancellationToken cancellationToken)
    {
        var (verification, moderatorId) = await LoadAsync(request.Id, cancellationToken);
        verification.Reject(moderatorId, request.Comment, timeProvider.GetUtcNow());
        notifier.VerificationReviewed(verification);
        moderator.Log(await db.Users.FirstAsync(u => u.Id == verification.UserId, cancellationToken), ModerationActionType.VerificationRejected, request.Comment);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<(VerificationRequest Request, Guid ModeratorId)> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var verification = await db.VerificationRequests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw new NotFoundException("Заявку не знайдено.");
        return VerificationReview.CanReview(verification, currentUser)
            ? (verification, me)
            : throw new ForbiddenAccessException("Власну заявку має розглянути інший модератор.");
    }
}
