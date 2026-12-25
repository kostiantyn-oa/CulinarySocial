using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Notifications;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Notifications;

/// <summary>Чого стосується рішення модерації: самого запису чи коментаря або відгуку під ним.</summary>
public enum NotificationSubject
{
    Content,
    Comment,
    Review,
}

/// <param name="Actor">null — рішення модератора або акаунт видалено</param>
/// <param name="Text">Початок коментаря чи відгуку або пояснення модератора</param>
public sealed record NotificationDto(
    Guid Id, NotificationType Type, AuthorSummaryDto? Actor, ContentLinkDto? Target, NotificationSubject Subject, string? Text, DateTimeOffset CreatedAt, bool IsRead);

public sealed record UnreadCountDto(int Count);

// ---------- Список і лічильник ----------

/// <summary>GET /api/me/notifications — новіші першими.</summary>
public sealed record GetNotificationsQuery(bool UnreadOnly = false, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<NotificationDto>>;

public sealed class GetNotificationsQueryValidator : AbstractValidator<GetNotificationsQuery>
{
    public GetNotificationsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

/// <summary>GET /api/me/notifications/unread-count — його фронтенд питає кожні 30 секунд, тому запит іде частковим індексом.</summary>
public sealed record GetUnreadCountQuery : IRequest<UnreadCountDto>;

internal sealed class NotificationQueriesHandler(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader, ContentLinkReader links)
    : IRequestHandler<GetNotificationsQuery, PagedResult<NotificationDto>>, IRequestHandler<GetUnreadCountQuery, UnreadCountDto>
{
    private const int ExcerptLength = 160;

    public async Task<UnreadCountDto> Handle(GetUnreadCountQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        return new UnreadCountDto(await db.Notifications.CountAsync(n => n.UserId == me && n.ReadAt == null, cancellationToken));
    }

    public async Task<PagedResult<NotificationDto>> Handle(GetNotificationsQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var query = db.Notifications.AsNoTracking().Where(n => n.UserId == me);
        if (request.UnreadOnly)
        {
            query = query.Where(n => n.ReadAt == null);
        }

        var total = await query.CountAsync(cancellationToken);
        var page = await query
            .OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        // Пов'язані дані — кількома запитами на всю сторінку, а не окремо на кожне сповіщення
        var actors = await loader.LoadActiveAuthorsAsync(Ids(page, n => n.ActorId), cancellationToken);
        var targets = await links.LoadAsync(page.Select(n => n.RecipeId), page.Select(n => n.BlogPostId), page.Select(n => n.MenuSetId), cancellationToken);
        var texts = await LoadTextsAsync(page, cancellationToken);

        var items = page.Select(n => new NotificationDto(
            n.Id,
            n.Type,
            n.ActorId is { } actorId ? actors.GetValueOrDefault(actorId) : null,
            (n.RecipeId ?? n.BlogPostId ?? n.MenuSetId) is { } targetId ? targets.GetValueOrDefault(targetId) : null,
            n.CommentId is not null ? NotificationSubject.Comment : n.ReviewId is not null ? NotificationSubject.Review : NotificationSubject.Content,
            n.Text ?? Excerpt(texts.GetValueOrDefault(n.Id)),
            n.CreatedAt,
            n.IsRead)).ToList();
        return new PagedResult<NotificationDto>(items, request.Page, request.PageSize, total);
    }

    /// <summary>Id сповіщення → текст події: коментар, відгук або відповідь автора. Лише невидалені.</summary>
    private async Task<Dictionary<Guid, string>> LoadTextsAsync(List<Notification> page, CancellationToken cancellationToken)
    {
        var commentIds = Ids(page, n => n.CommentId);
        var reviewIds = Ids(page, n => n.ReviewId);
        var comments = commentIds.Count == 0
            ? []
            : await db.Comments.Where(c => commentIds.Contains(c.Id) && !c.IsDeleted).Select(c => new { c.Id, c.Text }).ToListAsync(cancellationToken);
        var reviews = reviewIds.Count == 0
            ? []
            : await db.Reviews.Where(r => reviewIds.Contains(r.Id)).Select(r => new { r.Id, r.Text, r.AuthorReply }).ToListAsync(cancellationToken);
        var commentTexts = comments.ToDictionary(c => c.Id, c => c.Text);
        var reviewTexts = reviews.ToDictionary(r => r.Id);

        var result = new Dictionary<Guid, string>();
        foreach (var n in page)
        {
            var text = n.CommentId is { } commentId ? commentTexts.GetValueOrDefault(commentId)
                : n.ReviewId is { } reviewId && reviewTexts.GetValueOrDefault(reviewId) is { } review
                    ? n.Type == NotificationType.ReviewReply ? review.AuthorReply : review.Text
                    : null;
            if (text is not null)
            {
                result[n.Id] = text;
            }
        }
        return result;
    }

    private static List<Guid> Ids(List<Notification> page, Func<Notification, Guid?> id) => page.Select(id).OfType<Guid>().Distinct().ToList();

    private static string? Excerpt(string? text)
        => text is null || text.Length <= ExcerptLength ? text : text[..(ExcerptLength - 1)].TrimEnd() + "…";
}

// ---------- Прочитано ----------

/// <summary>POST /api/me/notifications/{id}/read — ідемпотентно; чуже сповіщення — 404.</summary>
public sealed record MarkNotificationReadCommand(Guid Id) : IRequest;

/// <summary>POST /api/me/notifications/read-all</summary>
public sealed record MarkAllNotificationsReadCommand : IRequest;

internal sealed class MarkNotificationsReadHandler(IApplicationDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<MarkNotificationReadCommand>, IRequestHandler<MarkAllNotificationsReadCommand>
{
    public async Task Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var notification = await db.Notifications.FirstOrDefaultAsync(n => n.Id == request.Id && n.UserId == me, cancellationToken)
            ?? throw new NotFoundException("Сповіщення не знайдено.");
        notification.MarkRead(timeProvider.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Один UPDATE: сповіщень можуть бути сотні, завантажувати їх у пам'ять не треба.</summary>
    public async Task Handle(MarkAllNotificationsReadCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        DateTimeOffset? now = timeProvider.GetUtcNow();
        await db.Notifications.Where(n => n.UserId == me && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), cancellationToken);
    }
}
