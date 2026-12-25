using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Chefs;

public enum VerificationStatus
{
    Pending,
    Approved,
    Rejected,
}

public static class VerificationConstraints
{
    /// <summary>Скільки опублікованих рецептів потрібно, щоб подати заявку</summary>
    public const int RequiredRecipes = 3;
    /// <summary>Повторна заявка після відмови — через стільки днів</summary>
    public const int RetryDays = 30;
    /// <summary>Фото дипломів — особисті документи: видаляються через стільки днів після рішення</summary>
    public const int PhotosRetentionDays = 30;

    public const int TextMinLength = 50;
    public const int TextMaxLength = 2000;
    public const int MaxLinks = 5;
    public const int LinkMaxLength = 300;
    public const int MaxPhotos = 5;
    public const int CommentMaxLength = 500;
}

/// <summary>Заявка на верифікацію кухаря: розповідь про досвід, посилання, необов'язкові фото дипломів.</summary>
public sealed class VerificationRequest : AuditableEntity
{
    private readonly List<VerificationPhoto> _photos = [];

    private VerificationRequest() { } // для EF Core

    public Guid UserId { get; private set; }
    public string Text { get; private set; } = null!;
    public List<string> Links { get; private set; } = [];
    public VerificationStatus Status { get; private set; }
    public Guid? ModeratorId { get; private set; }
    public string? ModeratorComment { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }

    public IReadOnlyCollection<VerificationPhoto> Photos => _photos.AsReadOnly();

    public static VerificationRequest Create(Guid userId, string text, IReadOnlyCollection<string> links, IReadOnlyCollection<Guid> photoIds)
    {
        var trimmed = text.Trim();
        if (trimmed.Length is < VerificationConstraints.TextMinLength or > VerificationConstraints.TextMaxLength)
        {
            throw new DomainException($"Розповідь про досвід — від {VerificationConstraints.TextMinLength} до {VerificationConstraints.TextMaxLength} символів.");
        }

        var cleanLinks = links.Select(l => l.Trim()).Where(l => l.Length > 0).Distinct().ToList();
        if (cleanLinks.Count > VerificationConstraints.MaxLinks || cleanLinks.Exists(l => l.Length > VerificationConstraints.LinkMaxLength || !IsHttpUrl(l)))
        {
            throw new DomainException($"До {VerificationConstraints.MaxLinks} посилань, кожне починається з https://");
        }

        var photos = photoIds.Distinct().ToList();
        if (photos.Count > VerificationConstraints.MaxPhotos)
        {
            throw new DomainException($"До заявки — не більше {VerificationConstraints.MaxPhotos} фото.");
        }

        var request = new VerificationRequest { UserId = userId, Text = trimmed, Links = cleanLinks };
        request._photos.AddRange(photos.Select((id, index) => new VerificationPhoto(request.Id, id, index)));
        return request;
    }

    public void Approve(Guid moderatorId, string? comment, DateTimeOffset now) => Review(VerificationStatus.Approved, moderatorId, comment, now);

    /// <summary>Причина відмови обов'язкова: людина має знати, що виправити.</summary>
    public void Reject(Guid moderatorId, string comment, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw new DomainException("Поясніть причину відмови.");
        }
        Review(VerificationStatus.Rejected, moderatorId, comment, now);
    }

    /// <summary>Коли можна подати наступну заявку; null — обмеження немає.</summary>
    public DateTimeOffset? RetryAt => Status == VerificationStatus.Rejected ? ReviewedAt?.AddDays(VerificationConstraints.RetryDays) : null;

    public static bool IsHttpUrl(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    private void Review(VerificationStatus status, Guid moderatorId, string? comment, DateTimeOffset now)
    {
        if (Status != VerificationStatus.Pending)
        {
            throw new DomainException("Заявку вже розглянуто.");
        }

        var trimmed = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (trimmed?.Length > VerificationConstraints.CommentMaxLength)
        {
            throw new DomainException($"Коментар — не більше {VerificationConstraints.CommentMaxLength} символів.");
        }

        Status = status;
        ModeratorId = moderatorId;
        ModeratorComment = trimmed;
        ReviewedAt = now;
    }
}

/// <summary>Фото диплома чи сертифіката.</summary>
public sealed class VerificationPhoto
{
    private VerificationPhoto() { } // для EF Core

    internal VerificationPhoto(Guid requestId, Guid mediaId, int order)
    {
        RequestId = requestId;
        MediaId = mediaId;
        Order = order;
    }

    public Guid RequestId { get; private set; }
    public Guid MediaId { get; private set; }
    public int Order { get; private set; }
}
