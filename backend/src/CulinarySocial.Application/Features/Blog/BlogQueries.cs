using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Models;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Blog;

// ---------- Стрічка постів ----------

/// <summary>GET /api/posts?tag=&amp;author= — опубліковані пости, новіші першими.</summary>
/// <param name="Tag">Slug тега</param>
/// <param name="Author">@username — вкладка «Блог» у профілі</param>
public sealed record GetPostsQuery(string? Tag, string? Author, int Page = 1, int PageSize = Paging.DefaultPageSize)
    : IRequest<PagedResult<BlogPostCardDto>>;

public sealed class GetPostsQueryValidator : AbstractValidator<GetPostsQuery>
{
    public GetPostsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetPostsQueryHandler(IApplicationDbContext db, BlogPostReader reader)
    : IRequestHandler<GetPostsQuery, PagedResult<BlogPostCardDto>>
{
    public async Task<PagedResult<BlogPostCardDto>> Handle(GetPostsQuery request, CancellationToken cancellationToken)
    {
        var posts = PublicPosts.Query(db).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Tag))
        {
            posts = posts.Where(p => p.Tags.Any(t => db.Tags.Any(x => x.Id == t.TagId && x.Slug == request.Tag)));
        }
        if (!string.IsNullOrWhiteSpace(request.Author))
        {
            var userName = User.NormalizeUserName(request.Author);
            posts = posts.Where(p => db.Users.Any(u => u.Id == p.AuthorId && u.UserName == userName));
        }

        var total = await posts.CountAsync(cancellationToken);
        var ids = await posts.OrderByDescending(p => p.PublishedAt).ThenBy(p => p.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
        return new PagedResult<BlogPostCardDto>(await reader.LoadCardsAsync(ids, cancellationToken), request.Page, request.PageSize, total);
    }
}

/// <summary>GET /api/posts/tags — теги, за якими є пости, з кількістю: порожній фільтр не показуємо.</summary>
public sealed record GetPostTagsQuery : IRequest<IReadOnlyList<TagCountDto>>;

internal sealed class GetPostTagsQueryHandler(IApplicationDbContext db) : IRequestHandler<GetPostTagsQuery, IReadOnlyList<TagCountDto>>
{
    public async Task<IReadOnlyList<TagCountDto>> Handle(GetPostTagsQuery request, CancellationToken cancellationToken)
    {
        var rows = await PublicPosts.Query(db)
            .SelectMany(p => p.Tags)
            .Join(db.Tags, pt => pt.TagId, t => t.Id, (pt, t) => new { t.Slug, t.Name, t.SortOrder })
            .GroupBy(x => new { x.Slug, x.Name, x.SortOrder })
            .Select(g => new { g.Key.Slug, g.Key.Name, g.Key.SortOrder, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.OrderByDescending(x => x.Count).ThenBy(x => x.SortOrder).Select(x => new TagCountDto(x.Slug, x.Name, x.Count)).ToList();
    }
}

// ---------- Сторінка поста ----------

/// <summary>GET /api/posts/{slug}</summary>
public sealed record GetPostQuery(string Slug) : IRequest<BlogPostDto>;

internal sealed class GetPostQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, BlogPostReader reader, RecipeCardLoader loader)
    : IRequestHandler<GetPostQuery, BlogPostDto>
{
    public async Task<BlogPostDto> Handle(GetPostQuery request, CancellationToken cancellationToken)
    {
        var post = await db.BlogPosts.AsNoTracking().Include(p => p.Tags)
            .FirstOrDefaultAsync(p => p.Slug == request.Slug
                && db.Users.Any(u => u.Id == p.AuthorId && u.Status != UserStatus.Deactivated), cancellationToken);
        if (post is null || !ContentAccess.CanView(post.Status, post.AuthorId, currentUser))
        {
            throw new NotFoundException("Пост не знайдено.");
        }

        var author = (await loader.LoadAuthorsAsync([post.AuthorId], cancellationToken))[post.AuthorId];
        var cover = post.CoverId is { } coverId ? (await loader.LoadMediaAsync([coverId], cancellationToken)).GetValueOrDefault(coverId) : null;
        var tags = await loader.LoadTagsAsync(post.Tags.Select(t => t.TagId), cancellationToken);
        var (images, recipes) = await reader.LoadEmbedsAsync(post.ContentHtml, cancellationToken);
        var me = currentUser.UserId;

        return new BlogPostDto(
            post.Id, post.Slug, post.Title, cover, author, tags.Select(t => t.Tag).ToList(),
            post.ContentHtml, images, recipes, post.ReadingMinutes, post.LikesCount, post.Status, post.PublishedAt, post.UpdatedAt,
            me == post.AuthorId,
            me is not null && await db.BlogPostLikes.AnyAsync(l => l.UserId == me && l.BlogPostId == post.Id, cancellationToken),
            me is not null && await db.Follows.AnyAsync(f => f.FollowerId == me && f.FolloweeId == post.AuthorId, cancellationToken));
    }
}

// ---------- Редактор ----------

/// <summary>GET /api/posts/{id}/edit — лише автор.</summary>
public sealed record GetPostForEditQuery(Guid Id) : IRequest<BlogPostEditorDto>;

internal sealed class GetPostForEditQueryHandler(ICurrentUser currentUser, BlogPostReader reader)
    : IRequestHandler<GetPostForEditQuery, BlogPostEditorDto>
{
    public async Task<BlogPostEditorDto> Handle(GetPostForEditQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        return await reader.ToEditorDtoAsync(await reader.LoadOwnedAsync(request.Id, me, cancellationToken), cancellationToken);
    }
}

// ---------- Студія ----------

/// <param name="Counts">Для вкладок «Усі / Чернетки / Опубліковані / Приховані»</param>
public sealed record StudioPostsDto(PagedResult<BlogPostCardDto> Posts, StudioContentCountsDto Counts);

/// <summary>GET /api/studio/posts?status= — власні пости, останні змінені першими.</summary>
public sealed record GetStudioPostsQuery(ContentStatus? Status, int Page = 1, int PageSize = Paging.DefaultPageSize) : IRequest<StudioPostsDto>;

public sealed class GetStudioPostsQueryValidator : AbstractValidator<GetStudioPostsQuery>
{
    public GetStudioPostsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, Paging.MaxPageSize);
    }
}

internal sealed class GetStudioPostsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, BlogPostReader reader)
    : IRequestHandler<GetStudioPostsQuery, StudioPostsDto>
{
    public async Task<StudioPostsDto> Handle(GetStudioPostsQuery request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var mine = db.BlogPosts.AsNoTracking().Where(p => p.AuthorId == me);
        var counts = await mine.GroupBy(p => p.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var filtered = request.Status is { } status ? mine.Where(p => p.Status == status) : mine;
        var total = request.Status is { } s ? counts.GetValueOrDefault(s) : counts.Values.Sum();
        var ids = await filtered.OrderByDescending(p => p.UpdatedAt).ThenBy(p => p.Id)
            .Skip(Paging.Skip(request.Page, request.PageSize)).Take(request.PageSize)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        return new StudioPostsDto(
            new PagedResult<BlogPostCardDto>(await reader.LoadCardsAsync(ids, cancellationToken), request.Page, request.PageSize, total),
            StudioContentCountsDto.From(counts));
    }
}
