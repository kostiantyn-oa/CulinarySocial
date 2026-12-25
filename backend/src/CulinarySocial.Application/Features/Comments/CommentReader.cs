using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Comments;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Comments;

/// <summary>Коментарі → DTO: автори, лайки й «мій лайк» — по одному запиту на всю сторінку.</summary>
internal sealed class CommentReader(IApplicationDbContext db, ICurrentUser currentUser, RecipeCardLoader loader)
{
    /// <param name="roots">Кореневі коментарі сторінки</param>
    /// <param name="replies">Відповіді до них (уже без видалених)</param>
    public async Task<IReadOnlyList<CommentDto>> BuildAsync(
        IReadOnlyList<Comment> roots, IReadOnlyList<Comment> replies, Guid contentOwnerId, CancellationToken cancellationToken)
    {
        var all = roots.Concat(replies).ToList();
        if (all.Count == 0)
        {
            return [];
        }

        var ids = all.Select(c => c.Id).ToList();
        var likes = await db.CommentLikes.AsNoTracking()
            .Where(l => ids.Contains(l.CommentId))
            .GroupBy(l => l.CommentId)
            .Select(g => new { CommentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CommentId, x => x.Count, cancellationToken);

        var me = currentUser.UserId;
        var likedByMe = me is { } userId
            ? (await db.CommentLikes.AsNoTracking()
                .Where(l => l.UserId == userId && ids.Contains(l.CommentId))
                .Select(l => l.CommentId)
                .ToListAsync(cancellationToken)).ToHashSet()
            : [];

        var authors = await loader.LoadActiveAuthorsAsync(all.Select(c => c.UserId).Distinct().ToList(), cancellationToken);
        var repliesByRoot = replies.ToLookup(r => r.ParentId);

        // Текст видаленого й прихованого коментаря не виходить за межі сервера
        static bool IsGone(Comment c) => c.IsDeleted || c.IsHidden;

        CommentDto Map(Comment c, IReadOnlyList<CommentDto> children) => new(
            c.Id,
            c.ParentId,
            IsGone(c) ? null : authors.GetValueOrDefault(c.UserId),
            IsGone(c) ? null : c.Text,
            c.IsEdited,
            c.IsDeleted,
            c.IsHidden,
            !IsGone(c) && c.UserId == contentOwnerId,
            likes.GetValueOrDefault(c.Id),
            likedByMe.Contains(c.Id),
            c.CreatedAt,
            !IsGone(c) && me == c.UserId,
            children);

        return roots
            .Select(root => Map(root, repliesByRoot[root.Id].OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).Select(r => Map(r, [])).ToList()))
            .ToList();
    }

    public async Task<CommentDto> BuildOneAsync(Guid commentId, Guid contentOwnerId, CancellationToken cancellationToken)
    {
        var comment = await db.Comments.AsNoTracking().FirstAsync(c => c.Id == commentId, cancellationToken);
        return (await BuildAsync([comment], [], contentOwnerId, cancellationToken))[0];
    }
}
