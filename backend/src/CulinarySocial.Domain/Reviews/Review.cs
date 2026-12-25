using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Reviews;

/// <summary>
/// Відгук = оцінка 1–5 + текст + до 5 фото. Один на користувача й рецепт (можна редагувати).
/// Автор рецепта може відповісти («Відповідь автора») і позначити найкращий («Вибір автора»).
/// </summary>
public sealed class Review : AuditableEntity, ISoftDeletable, IModerated
{
    private readonly List<ReviewPhoto> _photos = [];

    private Review() { } // для EF Core

    private Review(Guid recipeId, Guid userId)
    {
        RecipeId = recipeId;
        UserId = userId;
    }

    public Guid RecipeId { get; private set; }
    public Guid UserId { get; private set; }
    public int Rating { get; private set; }
    public string Text { get; private set; } = null!;
    /// <summary>«Адаптовано: без горіхів» — посилання на адаптацію Culinary Assistant (етап 7)</summary>
    public Guid? AdaptationId { get; private set; }
    public bool IsAuthorsChoice { get; private set; }
    public string? AuthorReply { get; private set; }
    public DateTimeOffset? AuthorReplyAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    /// <summary>Приховано модерацією: не показується й не впливає на рейтинг (глобальний фільтр запитів)</summary>
    public bool IsHidden { get; private set; }

    public IReadOnlyCollection<ReviewPhoto> Photos => _photos.AsReadOnly();
    public bool HasPhotos => _photos.Count > 0;

    public static Review Create(Guid recipeId, Guid userId, int rating, string text, IReadOnlyList<Guid> photoIds)
    {
        var review = new Review(recipeId, userId);
        review.Edit(rating, text, photoIds);
        return review;
    }

    public void Edit(int rating, string text, IReadOnlyList<Guid> photoIds)
    {
        if (rating is < ReviewConstraints.MinRating or > ReviewConstraints.MaxRating)
        {
            throw new DomainException("Оцінка — від 1 до 5 зірок.");
        }

        var trimmed = text.Trim();
        if (trimmed.Length == 0 || trimmed.Length > ReviewConstraints.TextMaxLength)
        {
            throw new DomainException($"Текст відгуку — від 1 до {ReviewConstraints.TextMaxLength} символів.");
        }

        var photos = photoIds.Distinct().ToList();
        if (photos.Count > ReviewConstraints.MaxPhotos)
        {
            throw new DomainException($"До відгуку — не більше {ReviewConstraints.MaxPhotos} фото.");
        }

        Rating = rating;
        Text = trimmed;
        SetPhotos(photos);
    }

    /// <summary>
    /// Відповідь автора рецепта — одна на відгук (не гілка обговорення). Її можна виправити;
    /// час першої відповіді зберігається.
    /// </summary>
    public void SetAuthorReply(string text, DateTimeOffset now)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0 || trimmed.Length > ReviewConstraints.ReplyMaxLength)
        {
            throw new DomainException($"Відповідь — від 1 до {ReviewConstraints.ReplyMaxLength} символів.");
        }

        AuthorReply = trimmed;
        AuthorReplyAt ??= now;
    }

    public void SetAuthorsChoice(bool value) => IsAuthorsChoice = value;

    /// <summary>«Вибір автора» знімається: автор міг тим часом відзначити інший відгук.</summary>
    public void Hide()
    {
        IsHidden = true;
        IsAuthorsChoice = false;
    }

    public void Unhide() => IsHidden = false;

    public void AttachAdaptation(Guid? adaptationId) => AdaptationId = adaptationId;

    /// <summary>Наявні фото не перестворюються (складений ключ), змінюється лише порядок.</summary>
    private void SetPhotos(List<Guid> mediaIds)
    {
        _photos.RemoveAll(p => !mediaIds.Contains(p.MediaId));
        for (var i = 0; i < mediaIds.Count; i++)
        {
            var existing = _photos.Find(p => p.MediaId == mediaIds[i]);
            if (existing is null)
            {
                _photos.Add(new ReviewPhoto(Id, mediaIds[i], i));
            }
            else
            {
                existing.SetOrder(i);
            }
        }
    }
}

public sealed class ReviewPhoto
{
    private ReviewPhoto() { } // для EF Core

    internal ReviewPhoto(Guid reviewId, Guid mediaId, int order)
    {
        ReviewId = reviewId;
        MediaId = mediaId;
        Order = order;
    }

    public Guid ReviewId { get; private set; }
    public Guid MediaId { get; private set; }
    public int Order { get; private set; }

    internal void SetOrder(int order) => Order = order;
}
