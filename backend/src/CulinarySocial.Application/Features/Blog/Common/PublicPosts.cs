using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Blog.Common;

/// <summary>Видимі всім пости: опубліковані, автор активний. Лайки й коментарі — лише для них.</summary>
internal static class PublicPosts
{
    public static IQueryable<BlogPost> Query(IApplicationDbContext db)
        => db.BlogPosts.Where(p => p.Status == ContentStatus.Published
            && db.Users.Any(u => u.Id == p.AuthorId && u.Status != UserStatus.Deactivated));

    public static async Task<(Guid Id, Guid AuthorId)> GetAsync(IApplicationDbContext db, Guid postId, CancellationToken cancellationToken)
    {
        var post = await Query(db).AsNoTracking()
            .Where(p => p.Id == postId)
            .Select(p => new { p.Id, p.AuthorId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Пост не знайдено.");
        return (post.Id, post.AuthorId);
    }
}
