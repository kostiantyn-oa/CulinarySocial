using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Blog;

public static class BlogConstraints
{
    public const int TitleMaxLength = 150;
    public const int SlugMaxLength = 170; // назва + суфікс «-2»
    public const int ContentMaxLength = 100_000;
    public const int ExcerptMaxLength = 220;
    public const int MaxTags = 5;
    public const int MaxRecipes = 20;
}

/// <summary>Вміст поста після перевірки: HTML очищено, вбудовані рецепти й фото існують.</summary>
/// <param name="Html">null — тексту ще немає (чернетка)</param>
/// <param name="Excerpt">Початок тексту — для картки в стрічці</param>
public sealed record BlogContent(string? Html, string? Excerpt, int ReadingMinutes, IReadOnlyCollection<Guid> RecipeIds);

/// <summary>Кулінарна історія верифікованого кухаря.</summary>
public sealed class BlogPost : AuditableEntity, ISoftDeletable, IModerated
{
    private readonly List<BlogPostTag> _tags = [];
    private readonly List<BlogPostRecipe> _recipes = [];

    private BlogPost() { } // для EF Core

    private BlogPost(Guid authorId, string title, string slug)
    {
        AuthorId = authorId;
        Title = NormalizeTitle(title);
        Slug = slug;
        ReadingMinutes = 1;
    }

    public Guid AuthorId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public Guid? CoverId { get; private set; }
    /// <summary>HTML з TinyMCE, очищений на бекенді; рецепти, фото й відео — мітками data-embed</summary>
    public string? ContentHtml { get; private set; }
    public string? Excerpt { get; private set; }
    /// <summary>Рахується автоматично з кількості слів</summary>
    public int ReadingMinutes { get; private set; }
    public ContentStatus Status { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    /// <summary>Денормалізований лічильник</summary>
    public int LikesCount { get; private set; }

    public IReadOnlyCollection<BlogPostTag> Tags => _tags.AsReadOnly();
    public IReadOnlyCollection<BlogPostRecipe> Recipes => _recipes.AsReadOnly();
    public bool WasEverPublished => PublishedAt is not null;

    public static BlogPost CreateDraft(Guid authorId, string title, string slug) => new(authorId, title, slug);

    public bool IsOwnedBy(Guid userId) => AuthorId == userId;

    public void Update(string title, Guid? coverId, BlogContent content, IReadOnlyCollection<Guid> tagIds)
    {
        if (content.Html?.Length > BlogConstraints.ContentMaxLength)
        {
            throw new DomainException($"Текст задовгий (максимум {BlogConstraints.ContentMaxLength} символів разом із форматуванням).");
        }
        if (Status == ContentStatus.Published && content.Html is null)
        {
            throw new DomainException("Опублікований пост не може бути порожнім.");
        }

        var tags = tagIds.Distinct().ToList();
        if (tags.Count > BlogConstraints.MaxTags)
        {
            throw new DomainException($"Тегів — не більше {BlogConstraints.MaxTags}.");
        }
        var recipes = content.RecipeIds.Distinct().ToList();
        if (recipes.Count > BlogConstraints.MaxRecipes)
        {
            throw new DomainException($"У пості — не більше {BlogConstraints.MaxRecipes} рецептів.");
        }

        Title = NormalizeTitle(title);
        CoverId = coverId;
        ContentHtml = content.Html;
        Excerpt = content.Excerpt;
        ReadingMinutes = Math.Max(1, content.ReadingMinutes);

        // Рядки, що лишилися, не чіпаємо — у БД підуть лише справжні зміни
        _tags.RemoveAll(t => !tags.Contains(t.TagId));
        _tags.AddRange(tags.Where(id => _tags.TrueForAll(t => t.TagId != id)).Select(id => new BlogPostTag(Id, id)).ToList());
        _recipes.RemoveAll(r => !recipes.Contains(r.RecipeId));
        _recipes.AddRange(recipes.Where(id => _recipes.TrueForAll(r => r.RecipeId != id)).Select(id => new BlogPostRecipe(Id, id)).ToList());
    }

    /// <summary>Адреса йде за назвою лише до першої публікації: потім на неї вже є посилання.</summary>
    public void ChangeSlug(string slug)
    {
        if (WasEverPublished)
        {
            throw new DomainException("Адресу опублікованого поста змінити не можна.");
        }
        Slug = slug;
    }

    /// <summary>Що заважає публікації (порожньо — можна). Роль і email перевіряє Application.</summary>
    public IReadOnlyList<string> GetPublishProblems() => ContentHtml is null ? ["Напишіть текст поста."] : [];

    public void Publish(DateTimeOffset now)
    {
        if (Status == ContentStatus.Hidden)
        {
            throw new DomainException("Пост приховано модератором.");
        }
        if (GetPublishProblems() is { Count: > 0 } problems)
        {
            throw new DomainException(string.Join(" ", problems));
        }

        Status = ContentStatus.Published;
        PublishedAt ??= now;
    }

    public bool IsHidden => Status == ContentStatus.Hidden;

    public void Hide() => Status = ContentStatus.Hidden;

    /// <summary>Модерація повертає запис. Якщо автор за цей час прибрав обов'язкове — він стає чернеткою.</summary>
    public void Unhide()
    {
        if (IsHidden)
        {
            Status = WasEverPublished && GetPublishProblems().Count == 0 ? ContentStatus.Published : ContentStatus.Draft;
        }
    }

    private static string NormalizeTitle(string title)
    {
        var normalized = string.Join(' ', title.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length is 0 or > BlogConstraints.TitleMaxLength
            ? throw new DomainException($"Назва поста — від 1 до {BlogConstraints.TitleMaxLength} символів.")
            : normalized;
    }
}

public sealed class BlogPostTag
{
    private BlogPostTag() { } // для EF Core

    internal BlogPostTag(Guid blogPostId, Guid tagId)
    {
        BlogPostId = blogPostId;
        TagId = tagId;
    }

    public Guid BlogPostId { get; private set; }
    public Guid TagId { get; private set; }
}

/// <summary>Рецепт, вбудований у текст поста карткою.</summary>
public sealed class BlogPostRecipe
{
    private BlogPostRecipe() { } // для EF Core

    internal BlogPostRecipe(Guid blogPostId, Guid recipeId)
    {
        BlogPostId = blogPostId;
        RecipeId = recipeId;
    }

    public Guid BlogPostId { get; private set; }
    public Guid RecipeId { get; private set; }
}

/// <summary>Лайк поста. Ключ — (UserId, BlogPostId).</summary>
public sealed class BlogPostLike
{
    private BlogPostLike() { } // для EF Core

    public BlogPostLike(Guid userId, Guid blogPostId, DateTimeOffset createdAt)
    {
        UserId = userId;
        BlogPostId = blogPostId;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public Guid BlogPostId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
