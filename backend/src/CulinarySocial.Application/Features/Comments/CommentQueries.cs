using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Comments;

/// <summary>
/// GET /api/comments?recipeId= (пізніше postId / menuSetId) — кореневі коментарі, новіші першими,
/// з усіма відповідями. Видалений корінь показується («Коментар видалено»), лише якщо в нього
/// лишилися відповіді; видалені відповіді не показуються. Прихований модерацією — так само.
/// </summary>
public sealed record GetCommentsQuery(Guid? RecipeId, Guid? PostId, Guid? MenuSetId, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<CommentsPageDto>;

public sealed class GetCommentsQueryValidator : AbstractValidator<GetCommentsQuery>
{
    public GetCommentsQueryValidator()
    {
        RuleFor(x => x.RecipeId)
            .Must((query, _) => CommentRules.HasSingleTarget(query.RecipeId, query.PostId, query.MenuSetId))
            .WithMessage(CommentRules.TargetMessage);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetCommentsQueryHandler(IApplicationDbContext db, CommentReader reader)
    : IRequestHandler<GetCommentsQuery, CommentsPageDto>
{
    public async Task<CommentsPageDto> Handle(GetCommentsQuery request, CancellationToken cancellationToken)
    {
        var target = await CommentTargets.ResolveAsync(db, request.RecipeId, request.PostId, request.MenuSetId, cancellationToken);
        var all = CommentTargets.CommentsOf(db, target).AsNoTracking();

        var roots = all.Where(c => c.ParentId == null
            && ((!c.IsDeleted && !c.IsHidden) || db.Comments.Any(r => r.ParentId == c.Id && !r.IsDeleted && !r.IsHidden)));

        var total = await roots.CountAsync(cancellationToken);
        var commentsCount = await all.CountAsync(c => !c.IsDeleted && !c.IsHidden, cancellationToken);
        var page = await roots
            .OrderByDescending(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize))
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var rootIds = page.Select(c => (Guid?)c.Id).ToList();
        var replies = rootIds.Count == 0
            ? []
            : await all.Where(c => rootIds.Contains(c.ParentId) && !c.IsDeleted && !c.IsHidden).ToListAsync(cancellationToken);

        var items = await reader.BuildAsync(page, replies, target.OwnerId, cancellationToken);
        return new CommentsPageDto(items, request.Page, request.PageSize, total, commentsCount);
    }
}
