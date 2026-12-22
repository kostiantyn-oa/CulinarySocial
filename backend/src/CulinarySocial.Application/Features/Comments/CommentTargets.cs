using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Comments;

namespace CulinarySocial.Application.Features.Comments;

/// <summary>Об'єкт обговорення: зараз — рецепт; блог-пости й сети меню (етап 8) додаються сюди ж.</summary>
internal sealed record CommentTarget(Guid? RecipeId, Guid? PostId, Guid? MenuSetId, Guid OwnerId);

internal static class CommentTargets
{
    /// <summary>Коментувати й читати можна лише видимий об'єкт (опублікований, автор активний), інакше 404.</summary>
    public static async Task<CommentTarget> ResolveAsync(
        IApplicationDbContext db, Guid? recipeId, Guid? postId, Guid? menuSetId, CancellationToken cancellationToken)
    {
        if (recipeId is { } id)
        {
            var (resolvedId, authorId) = await PublicRecipes.GetAsync(db, id, cancellationToken);
            return new CommentTarget(resolvedId, null, null, authorId);
        }

        throw new NotFoundException(postId is not null ? "Пост не знайдено." : "Сет меню не знайдено.");
    }

    public static Task<CommentTarget> ResolveAsync(IApplicationDbContext db, Comment comment, CancellationToken cancellationToken)
        => ResolveAsync(db, comment.RecipeId, comment.BlogPostId, comment.MenuSetId, cancellationToken);

    public static IQueryable<Comment> CommentsOf(IApplicationDbContext db, CommentTarget target)
        => db.Comments.Where(c => c.RecipeId == target.RecipeId && c.BlogPostId == target.PostId && c.MenuSetId == target.MenuSetId);
}
