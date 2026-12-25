using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Notifications;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Common.Seeding.Demo;

/// <summary>Події з БД, з яких відновлюються сповіщення демо-користувачів.</summary>
public sealed record DemoActivity(
    IReadOnlySet<Guid> UserIds, IReadOnlyCollection<Recipe> Recipes, IReadOnlyCollection<BlogPost> Posts, IReadOnlyCollection<MenuSet> Menus,
    IReadOnlyCollection<Follow> Follows, IReadOnlyCollection<Review> Reviews, IReadOnlyCollection<Comment> Comments);

/// <summary>
/// Сповіщення про вже наявні демо-відгуки, коментарі, підписки й публікації останніх двох тижнів:
/// демо-дані записуються напряму, минаючи обробники, які зазвичай сповіщають. Старші за два дні — вже прочитані.
/// </summary>
public static class DemoNotifications
{
    private const int Days = 14;
    private const int UnreadDays = 2;

    public static List<Notification> Build(DemoActivity activity, DateTimeOffset now)
    {
        var from = now.AddDays(-Days);
        var owners = activity.Recipes.ToDictionary(r => r.Id, r => r.AuthorId);
        foreach (var post in activity.Posts) owners[post.Id] = post.AuthorId;
        foreach (var menu in activity.Menus) owners[menu.Id] = menu.AuthorId;
        var roots = activity.Comments.Where(c => c.ParentId is null).ToDictionary(c => c.Id, c => c.UserId);

        var result = new List<Notification>();
        result.AddRange(activity.Recipes.SelectMany(r => ForFollowers(r.AuthorId, r.PublishedAt,
            (to, at) => new Notification(to, NotificationType.NewRecipe, r.AuthorId, at) { RecipeId = r.Id })));
        result.AddRange(activity.Posts.SelectMany(p => ForFollowers(p.AuthorId, p.PublishedAt,
            (to, at) => new Notification(to, NotificationType.NewPost, p.AuthorId, at) { BlogPostId = p.Id })));
        result.AddRange(activity.Menus.SelectMany(m => ForFollowers(m.AuthorId, m.PublishedAt,
            (to, at) => new Notification(to, NotificationType.NewMenuSet, m.AuthorId, at) { MenuSetId = m.Id })));

        result.AddRange(activity.Follows.Select(f => new Notification(f.FolloweeId, NotificationType.NewFollower, f.FollowerId, f.CreatedAt)));

        foreach (var review in activity.Reviews.Where(r => owners.ContainsKey(r.RecipeId)))
        {
            var author = owners[review.RecipeId];
            result.Add(new Notification(author, NotificationType.NewReview, review.UserId, review.CreatedAt) { RecipeId = review.RecipeId, ReviewId = review.Id });
            if (review.AuthorReplyAt is { } repliedAt)
            {
                result.Add(new Notification(review.UserId, NotificationType.ReviewReply, author, repliedAt) { RecipeId = review.RecipeId, ReviewId = review.Id });
            }
            if (review.IsAuthorsChoice)
            {
                var at = review.CreatedAt.AddHours(5) < now ? review.CreatedAt.AddHours(5) : now;
                result.Add(new Notification(review.UserId, NotificationType.AuthorsChoice, author, at) { RecipeId = review.RecipeId, ReviewId = review.Id });
            }
        }

        foreach (var comment in activity.Comments)
        {
            var target = comment.RecipeId ?? comment.BlogPostId ?? comment.MenuSetId;
            if (target is null || !owners.TryGetValue(target.Value, out var owner))
            {
                continue;
            }
            Guid? repliedTo = comment.ParentId is { } parentId ? roots.GetValueOrDefault(parentId, comment.UserId) : null;
            if (repliedTo is { } to && to != comment.UserId)
            {
                result.Add(ForComment(to, NotificationType.CommentReply, comment));
            }
            if (owner != comment.UserId && owner != repliedTo)
            {
                result.Add(ForComment(owner, NotificationType.NewComment, comment));
            }
        }

        result = result.Where(n => n.CreatedAt >= from && activity.UserIds.Contains(n.UserId)).ToList();
        result.Where(n => n.CreatedAt < now.AddDays(-UnreadDays)).ToList().ForEach(n => n.MarkRead(n.CreatedAt.AddHours(3)));
        return result;

        IEnumerable<Notification> ForFollowers(Guid authorId, DateTimeOffset? publishedAt, Func<Guid, DateTimeOffset, Notification> create)
            => publishedAt is { } at
                ? activity.Follows.Where(f => f.FolloweeId == authorId && f.CreatedAt < at).Select(f => create(f.FollowerId, at))
                : [];
    }

    private static Notification ForComment(Guid to, NotificationType type, Comment comment) => new(to, type, comment.UserId, comment.CreatedAt)
    {
        RecipeId = comment.RecipeId,
        BlogPostId = comment.BlogPostId,
        MenuSetId = comment.MenuSetId,
        CommentId = comment.Id,
    };
}
