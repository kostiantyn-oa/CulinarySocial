using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Blog;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Blog.Common;

/// <summary>Пости → DTO: картки за списком id (порядок зберігається), вбудовані рецепти й фото, форма редактора.</summary>
internal sealed class BlogPostReader(IApplicationDbContext db, RecipeCardLoader loader)
{
    public async Task<IReadOnlyList<BlogPostCardDto>> LoadCardsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var idList = ids.Distinct().ToList();
        // без ContentHtml: текст поста картці не потрібен
        var rows = await db.BlogPosts.AsNoTracking()
            .Where(p => idList.Contains(p.Id))
            .Select(p => new
            {
                p.Id, p.Slug, p.Title, p.Excerpt, p.CoverId, p.AuthorId, p.ReadingMinutes, p.LikesCount, p.Status, p.PublishedAt, p.UpdatedAt,
                TagIds = p.Tags.Select(t => t.TagId).ToList(),
            })
            .ToListAsync(cancellationToken);

        var authors = await loader.LoadAuthorsAsync(rows.Select(r => r.AuthorId).Distinct().ToList(), cancellationToken);
        var covers = await loader.LoadMediaAsync(rows.Select(r => r.CoverId).OfType<Guid>().ToList(), cancellationToken);
        var tags = await loader.LoadTagsAsync(rows.SelectMany(r => r.TagIds), cancellationToken);
        var byId = rows.ToDictionary(r => r.Id);

        return ids.Where(byId.ContainsKey).Select(id => byId[id])
            .Select(p => new BlogPostCardDto(
                p.Id, p.Slug, p.Title, p.Excerpt,
                p.CoverId is { } coverId ? covers.GetValueOrDefault(coverId) : null,
                authors[p.AuthorId],
                tags.Where(t => p.TagIds.Contains(t.Id)).Select(t => t.Tag).ToList(),
                p.ReadingMinutes, p.LikesCount, p.Status, p.PublishedAt, p.UpdatedAt))
            .ToList();
    }

    /// <summary>Дані для міток у тексті: власні фото поста й рецепти, що досі опубліковані.</summary>
    public async Task<(IReadOnlyList<MediaRefDto> Images, IReadOnlyList<RecipeCardDto> Recipes)> LoadEmbedsAsync(
        string? html, CancellationToken cancellationToken)
    {
        var embeds = ArticleContent.Embeds(html);
        var images = await loader.LoadMediaAsync(ArticleContent.Ids(embeds, EmbedKind.Image).ToList(), cancellationToken);
        var recipeIds = ArticleContent.Ids(embeds, EmbedKind.Recipe);
        if (recipeIds.Count == 0)
        {
            return (images.Values.ToList(), []);
        }

        var visible = await PublicRecipes.Query(db).Where(r => recipeIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(cancellationToken);
        return (images.Values.ToList(), await loader.LoadAsync(visible, cancellationToken));
    }

    public async Task<BlogPost> LoadOwnedAsync(Guid postId, Guid userId, CancellationToken cancellationToken)
    {
        var post = await db.BlogPosts.Include(p => p.Tags).Include(p => p.Recipes)
            .FirstOrDefaultAsync(p => p.Id == postId, cancellationToken)
            ?? throw new NotFoundException("Пост не знайдено.");
        return post.IsOwnedBy(userId) ? post : throw new ForbiddenAccessException("Редагувати пост може лише його автор.");
    }

    public async Task<BlogPostEditorDto> ToEditorDtoAsync(BlogPost post, CancellationToken cancellationToken)
    {
        var (images, recipes) = await LoadEmbedsAsync(post.ContentHtml, cancellationToken);
        var cover = post.CoverId is { } coverId
            ? (await loader.LoadMediaAsync([coverId], cancellationToken)).GetValueOrDefault(coverId)
            : null;
        return new BlogPostEditorDto(
            post.Id, post.Slug, post.Status, post.Title, cover, post.ContentHtml, images, recipes,
            post.Tags.Select(t => t.TagId).ToList(), post.ReadingMinutes, post.PublishedAt, post.UpdatedAt, post.GetPublishProblems());
    }
}
