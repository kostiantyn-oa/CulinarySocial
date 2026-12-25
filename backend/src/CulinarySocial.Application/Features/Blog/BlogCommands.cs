using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Security;
using CulinarySocial.Application.Common.Text;
using CulinarySocial.Application.Features.Blog.Common;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Application.Features.Recipes.LikeRecipe;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Notifications;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Blog;

/// <summary>Дані з редактора поста — однакові для створення, збереження й автозбереження.</summary>
public sealed record SavePostRequest(string Title, Guid? CoverId, string? ContentHtml, IReadOnlyList<Guid> TagIds);

public sealed class SavePostRequestValidator : AbstractValidator<SavePostRequest>
{
    public SavePostRequestValidator()
    {
        RuleFor(x => x.Title)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Вкажіть назву поста.")
            .MaximumLength(BlogConstraints.TitleMaxLength).WithMessage($"Не більше {BlogConstraints.TitleMaxLength} символів.");
        RuleFor(x => x.ContentHtml).MaximumLength(BlogConstraints.ContentMaxLength).WithMessage("Текст задовгий. Розбийте його на кілька постів.");
        RuleFor(x => x.TagIds).NotNull().Must(t => t.Distinct().Count() <= BlogConstraints.MaxTags)
            .WithMessage($"Не більше {BlogConstraints.MaxTags} тегів.");
    }
}

/// <summary>Застосовує дані редактора: очищає HTML, перевіряє вбудоване, обкладинку й теги, рахує час читання.</summary>
internal sealed class BlogPostWriter(IApplicationDbContext db, IHtmlSanitizer sanitizer)
{
    private const string SlugFallback = "post";

    public async Task ApplyAsync(BlogPost post, SavePostRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var failures = new List<ValidationFailure>();
        if (request.CoverId is { } coverId && !await db.MediaFiles.AnyAsync(m => m.Id == coverId && m.OwnerId == userId, cancellationToken))
        {
            failures.Add(new ValidationFailure("Post.CoverId", "Обкладинку не знайдено. Завантажте її ще раз."));
        }
        var tagIds = request.TagIds.Distinct().ToList();
        if (tagIds.Count > 0 && await db.Tags.CountAsync(t => tagIds.Contains(t.Id), cancellationToken) != tagIds.Count)
        {
            failures.Add(new ValidationFailure("Post.TagIds", "Невідомий тег."));
        }
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        post.Update(request.Title, request.CoverId, await BuildContentAsync(post, request.ContentHtml, userId, cancellationToken), tagIds);

        var baseSlug = ContentSlug.CreateBase(post.Title, SlugFallback);
        if (!post.WasEverPublished && !ContentSlug.Matches(post.Slug, baseSlug))
        {
            post.ChangeSlug(await GenerateSlugAsync(baseSlug, post.Id, cancellationToken));
        }
    }

    private async Task<BlogContent> BuildContentAsync(BlogPost post, string? rawHtml, Guid userId, CancellationToken cancellationToken)
    {
        var html = sanitizer.SanitizeArticle(rawHtml);
        var embeds = ArticleContent.Embeds(html);
        var imageIds = ArticleContent.Ids(embeds, EmbedKind.Image);
        var recipeIds = ArticleContent.Ids(embeds, EmbedKind.Recipe);

        // Фото — лише власні; рецепти — опубліковані або ті, що вже були в пості (автор міг їх тимчасово приховати)
        var ownImages = (await db.MediaFiles.Where(m => imageIds.Contains(m.Id) && m.OwnerId == userId).Select(m => m.Id)
            .ToListAsync(cancellationToken)).ToHashSet();
        var recipes = (await PublicRecipes.Query(db).Where(r => recipeIds.Contains(r.Id)).Select(r => r.Id)
            .ToListAsync(cancellationToken)).Concat(post.Recipes.Select(r => r.RecipeId)).ToHashSet();

        var clean = ArticleContent.Normalize(html, embed => embed.Kind switch
        {
            EmbedKind.Image => ownImages.Contains(Guid.Parse(embed.Id)),
            EmbedKind.Recipe => recipes.Contains(Guid.Parse(embed.Id)),
            _ => true,
        });

        var text = ArticleContent.PlainText(clean);
        return new BlogContent(
            clean, ArticleContent.Excerpt(text), ArticleContent.ReadingMinutes(text),
            ArticleContent.Ids(ArticleContent.Embeds(clean), EmbedKind.Recipe));
    }

    public async Task<string> GenerateSlugAsync(string baseSlug, Guid postId, CancellationToken cancellationToken)
    {
        var prefix = baseSlug + "-";
        // IgnoreQueryFilters: м'яко видалені пости теж тримають свій slug (унікальний індекс)
        var taken = await db.BlogPosts.IgnoreQueryFilters()
            .Where(p => p.Id != postId && (p.Slug == baseSlug || p.Slug.StartsWith(prefix)))
            .Select(p => p.Slug)
            .ToListAsync(cancellationToken);
        return ContentSlug.Pick(baseSlug, taken.ToHashSet());
    }

    public static string DraftSlug(string title) => ContentSlug.CreateBase(title, SlugFallback);
}

// ---------- Створити, зберегти, опублікувати, видалити ----------

/// <summary>POST /api/posts — нова чернетка (лише кухар).</summary>
public sealed record CreatePostCommand(SavePostRequest Post) : IRequest<BlogPostEditorDto>;

public sealed class CreatePostCommandValidator : AbstractValidator<CreatePostCommand>
{
    public CreatePostCommandValidator() => RuleFor(x => x.Post).NotNull().SetValidator(new SavePostRequestValidator());
}

internal sealed class CreatePostCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, BlogPostWriter writer, BlogPostReader reader)
    : IRequestHandler<CreatePostCommand, BlogPostEditorDto>
{
    public async Task<BlogPostEditorDto> Handle(CreatePostCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var post = BlogPost.CreateDraft(me, request.Post.Title, slug: "draft");
        post.ChangeSlug(await writer.GenerateSlugAsync(BlogPostWriter.DraftSlug(post.Title), post.Id, cancellationToken));
        await writer.ApplyAsync(post, request.Post, me, cancellationToken);
        db.BlogPosts.Add(post);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.ToEditorDtoAsync(post, cancellationToken);
    }
}

/// <summary>PUT /api/posts/{id} — збереження й автозбереження чернетки.</summary>
public sealed record UpdatePostCommand(Guid Id, SavePostRequest Post) : IRequest<BlogPostEditorDto>;

public sealed class UpdatePostCommandValidator : AbstractValidator<UpdatePostCommand>
{
    public UpdatePostCommandValidator() => RuleFor(x => x.Post).NotNull().SetValidator(new SavePostRequestValidator());
}

internal sealed class UpdatePostCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, BlogPostWriter writer, BlogPostReader reader)
    : IRequestHandler<UpdatePostCommand, BlogPostEditorDto>
{
    public async Task<BlogPostEditorDto> Handle(UpdatePostCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var post = await reader.LoadOwnedAsync(request.Id, me, cancellationToken);
        await writer.ApplyAsync(post, request.Post, me, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.ToEditorDtoAsync(post, cancellationToken);
    }
}

/// <summary>POST /api/posts/{id}/publish</summary>
public sealed record PublishPostCommand(Guid Id) : IRequest<BlogPostEditorDto>;

internal sealed class PublishPostCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, BlogPostReader reader, TimeProvider timeProvider, Notifier notifier)
    : IRequestHandler<PublishPostCommand, BlogPostEditorDto>
{
    public async Task<BlogPostEditorDto> Handle(PublishPostCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var post = await reader.LoadOwnedAsync(request.Id, me, cancellationToken);
        await EmailConfirmationGuard.EnsureConfirmedAsync(db, me, "Підтвердьте email, щоб публікувати пости.", cancellationToken);
        var isFirstPublication = !post.WasEverPublished;
        post.Publish(timeProvider.GetUtcNow());
        if (isFirstPublication)
        {
            await notifier.PublishedAsync(NotificationType.NewPost, post.Id, me, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
        return await reader.ToEditorDtoAsync(post, cancellationToken);
    }
}

/// <summary>DELETE /api/posts/{id} — м'яко, лише автор.</summary>
public sealed record DeletePostCommand(Guid Id) : IRequest;

internal sealed class DeletePostCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<DeletePostCommand>
{
    public async Task Handle(DeletePostCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        // без тегів і рецептів: інакше Remove каскадом стер би їхні рядки, хоча видалення м'яке
        var post = await db.BlogPosts.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("Пост не знайдено.");
        if (!post.IsOwnedBy(me))
        {
            throw new ForbiddenAccessException("Видалити пост може лише його автор.");
        }
        db.BlogPosts.Remove(post); // interceptor → DeletedAt
        await db.SaveChangesAsync(cancellationToken);
    }
}

// ---------- Лайк ----------

/// <summary>POST /api/posts/{id}/like — ідемпотентно.</summary>
public sealed record LikePostCommand(Guid PostId) : IRequest<LikeStateDto>;

/// <summary>DELETE /api/posts/{id}/like</summary>
public sealed record UnlikePostCommand(Guid PostId) : IRequest<LikeStateDto>;

internal sealed class LikePostCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, TimeProvider timeProvider)
    : IRequestHandler<LikePostCommand, LikeStateDto>, IRequestHandler<UnlikePostCommand, LikeStateDto>
{
    public async Task<LikeStateDto> Handle(LikePostCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (postId, _) = await PublicPosts.GetAsync(db, request.PostId, cancellationToken);
        if (!await db.BlogPostLikes.AnyAsync(l => l.UserId == me && l.BlogPostId == postId, cancellationToken))
        {
            db.BlogPostLikes.Add(new BlogPostLike(me, postId, timeProvider.GetUtcNow()));
            await db.SaveChangesAsync(cancellationToken);
            await PostCounters.RefreshLikesAsync(db, [postId], cancellationToken);
        }
        return new LikeStateDto(true, await CountAsync(postId, cancellationToken));
    }

    public async Task<LikeStateDto> Handle(UnlikePostCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (postId, _) = await PublicPosts.GetAsync(db, request.PostId, cancellationToken);
        if (await db.BlogPostLikes.FirstOrDefaultAsync(l => l.UserId == me && l.BlogPostId == postId, cancellationToken) is { } like)
        {
            db.BlogPostLikes.Remove(like);
            await db.SaveChangesAsync(cancellationToken);
            await PostCounters.RefreshLikesAsync(db, [postId], cancellationToken);
        }
        return new LikeStateDto(false, await CountAsync(postId, cancellationToken));
    }

    private Task<int> CountAsync(Guid postId, CancellationToken cancellationToken)
        => db.BlogPosts.AsNoTracking().Where(p => p.Id == postId).Select(p => p.LikesCount).FirstAsync(cancellationToken);
}

/// <summary>Лічильник перераховується від фактичних рядків, а не «+1/−1» — як у рецептів.</summary>
internal static class PostCounters
{
    public static async Task RefreshLikesAsync(IApplicationDbContext db, IReadOnlyCollection<Guid> postIds, CancellationToken cancellationToken)
    {
        if (postIds.Count == 0)
        {
            return;
        }
        var ids = postIds.Distinct().ToList();
        await db.BlogPosts.Where(p => ids.Contains(p.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.LikesCount, p => db.BlogPostLikes.Count(l => l.BlogPostId == p.Id)), cancellationToken);
    }
}
