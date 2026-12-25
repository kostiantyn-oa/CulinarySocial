using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Moderation;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Moderation;

/// <param name="ModeratorName">null — дію виконала система</param>
/// <param name="Label">Назва об'єкта на момент дії</param>
/// <param name="CanRestore">Цей запис досі приховано — його можна повернути на сайт</param>
public sealed record ModerationLogDto(
    Guid Id, ModerationActionType Type, string? ModeratorName, ModerationTargetType TargetType, Guid TargetId, string Label, string? Reason,
    DateTimeOffset CreatedAt, ModeratedItemDto? Item, bool CanRestore);

/// <summary>GET /api/moderation/log?type= — хто, що, коли й чому; новіші першими.</summary>
public sealed record GetModerationLogQuery(ModerationActionType? Type = null, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<ModerationLogDto>>;

public sealed class GetModerationLogQueryValidator : AbstractValidator<GetModerationLogQuery>
{
    public GetModerationLogQueryValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

/// <summary>Скільки чекає рішення в кожній черзі — для вкладок панелі.</summary>
/// <param name="Reports">Об'єктів зі скаргами, а не самих скарг</param>
public sealed record ModerationCountsDto(int Reports, int Appeals, int Verifications, int Ingredients);

/// <summary>GET /api/moderation/counts</summary>
public sealed record GetModerationCountsQuery : IRequest<ModerationCountsDto>;

internal sealed class ModerationOverviewHandler(IApplicationDbContext db, ModeratedItems items, Moderator moderator, RecipeCardLoader loader)
    : IRequestHandler<GetModerationLogQuery, PagedResult<ModerationLogDto>>, IRequestHandler<GetModerationCountsQuery, ModerationCountsDto>
{
    public async Task<PagedResult<ModerationLogDto>> Handle(GetModerationLogQuery request, CancellationToken cancellationToken)
    {
        var query = db.ModerationActions.AsNoTracking();
        if (request.Type is { } type)
        {
            query = query.Where(a => a.Type == type);
        }

        var total = await query.CountAsync(cancellationToken);
        var page = await query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var moderators = await loader.LoadAuthorsAsync(page.Select(a => a.ModeratorId).OfType<Guid>().Distinct().ToList(), cancellationToken);
        var cards = await items.LoadAsync(page.Select(a => (a.TargetType, a.TargetId)), cancellationToken);

        var result = page.Select(a =>
        {
            var card = cards.GetValueOrDefault((a.TargetType, a.TargetId));
            return new ModerationLogDto(
                a.Id, a.Type, a.ModeratorId is { } id ? moderators.GetValueOrDefault(id)?.DisplayName ?? "Модератор" : null,
                a.TargetType, a.TargetId, a.Label, a.Reason, a.CreatedAt, card,
                a.Type is ModerationActionType.ContentHidden or ModerationActionType.AutoHidden
                    && card is { IsHidden: true, IsDeleted: false } && (card.Author is null || moderator.CanModerate(card.Author.Id)));
        }).ToList();
        return new PagedResult<ModerationLogDto>(result, request.Page, request.PageSize, total);
    }

    public async Task<ModerationCountsDto> Handle(GetModerationCountsQuery request, CancellationToken cancellationToken) => new(
        await db.Reports.Where(r => r.Status == ReportStatus.Pending).Select(r => new { r.TargetType, r.TargetId }).Distinct().CountAsync(cancellationToken),
        await db.ContentAppeals.CountAsync(a => a.Status == AppealStatus.Pending, cancellationToken),
        await db.VerificationRequests.CountAsync(r => r.Status == VerificationStatus.Pending, cancellationToken),
        await db.Ingredients.CountAsync(i => i.Status == IngredientStatus.Pending, cancellationToken));
}
