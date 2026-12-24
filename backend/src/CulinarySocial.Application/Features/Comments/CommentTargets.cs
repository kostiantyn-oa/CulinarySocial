using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Application.Features.Menus;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Comments;

namespace CulinarySocial.Application.Features.Comments;

/// <summary>Об'єкт обговорення: рецепт, блог-пост або сет меню.</summary>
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

        if (postId is { } post)
        {
            var (resolvedId, authorId) = await PublicPosts.GetAsync(db, post, cancellationToken);
            return new CommentTarget(null, resolvedId, null, authorId);
        }

        if (menuSetId is { } menu)
        {
            var (resolvedId, authorId) = await PublicMenus.GetAsync(db, menu, cancellationToken);
            return new CommentTarget(null, null, resolvedId, authorId);
        }

        throw new ArgumentException("Об'єкт обговорення не вказано."); // відсіює валідатор
    }

    public static Task<CommentTarget> ResolveAsync(IApplicationDbContext db, Comment comment, CancellationToken cancellationToken)
        => ResolveAsync(db, comment.RecipeId, comment.BlogPostId, comment.MenuSetId, cancellationToken);

    public static Comment NewComment(CommentTarget target, Guid userId, string text)
        => target switch
        {
            { RecipeId: { } recipeId } => Comment.ForRecipe(recipeId, userId, text),
            { PostId: { } postId } => Comment.ForPost(postId, userId, text),
            _ => Comment.ForMenu(target.MenuSetId!.Value, userId, text),
        };

    public static IQueryable<Comment> CommentsOf(IApplicationDbContext db, CommentTarget target)
        => db.Comments.Where(c => c.RecipeId == target.RecipeId && c.BlogPostId == target.PostId && c.MenuSetId == target.MenuSetId);
}
