using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Verification;

/// <param name="RetryAt">Після відмови: коли можна подати знову; null — обмеження немає</param>
/// <param name="CanApply">Усі умови виконано — показати форму</param>
public sealed record EligibilityDto(
    bool IsChef, bool EmailConfirmed, int PublishedRecipes, int RequiredRecipes, bool HasPending, DateTimeOffset? RetryAt, bool CanApply);

public sealed record VerificationRequestDto(
    Guid Id,
    string Text,
    IReadOnlyList<string> Links,
    IReadOnlyList<MediaRefDto> Photos,
    VerificationStatus Status,
    string? ModeratorComment,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);

/// <summary>Умови й перетворення заявки на DTO — спільні для кухаря й модератора.</summary>
internal sealed class VerificationReader(IApplicationDbContext db, RecipeCardLoader loader, TimeProvider timeProvider)
{
    public async Task<EligibilityDto> GetEligibilityAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking().Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UnauthorizedException();
        var isChef = user.HasRole(Role.Chef);
        var published = await db.Recipes.CountAsync(r => r.AuthorId == userId && r.Status == RecipeStatus.Published, cancellationToken);
        var last = await GetLastAsync(userId, cancellationToken);
        var hasPending = last?.Status == VerificationStatus.Pending;
        var retryAt = last?.RetryAt is { } at && at > timeProvider.GetUtcNow() ? last.RetryAt : null;

        return new EligibilityDto(
            isChef, user.EmailConfirmed, published, VerificationConstraints.RequiredRecipes, hasPending, retryAt,
            !isChef && user.EmailConfirmed && published >= VerificationConstraints.RequiredRecipes && !hasPending && retryAt is null);
    }

    public Task<VerificationRequest?> GetLastAsync(Guid userId, CancellationToken cancellationToken)
        => db.VerificationRequests.AsNoTracking().Include(r => r.Photos)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<VerificationRequestDto>> ToDtosAsync(IReadOnlyList<VerificationRequest> requests, CancellationToken cancellationToken)
    {
        var media = await loader.LoadMediaAsync(requests.SelectMany(r => r.Photos).Select(p => p.MediaId).Distinct().ToList(), cancellationToken);
        return requests.Select(r => new VerificationRequestDto(
            r.Id, r.Text, r.Links,
            r.Photos.OrderBy(p => p.Order).Select(p => media.GetValueOrDefault(p.MediaId)).OfType<MediaRefDto>().ToList(),
            r.Status, r.ModeratorComment, r.CreatedAt, r.ReviewedAt)).ToList();
    }
}

// ---------- Умови й моя заявка ----------

/// <summary>GET /api/verification/eligibility</summary>
public sealed record GetEligibilityQuery : IRequest<EligibilityDto>;

/// <summary>GET /api/verification — остання моя заявка (null — ще не подавав).</summary>
public sealed record GetMyVerificationQuery : IRequest<VerificationRequestDto?>;

internal sealed class MyVerificationQueryHandler(ICurrentUser currentUser, VerificationReader reader)
    : IRequestHandler<GetEligibilityQuery, EligibilityDto>, IRequestHandler<GetMyVerificationQuery, VerificationRequestDto?>
{
    public Task<EligibilityDto> Handle(GetEligibilityQuery request, CancellationToken cancellationToken)
        => reader.GetEligibilityAsync(currentUser.UserId ?? throw new UnauthorizedException(), cancellationToken);

    public async Task<VerificationRequestDto?> Handle(GetMyVerificationQuery request, CancellationToken cancellationToken)
    {
        var last = await reader.GetLastAsync(currentUser.UserId ?? throw new UnauthorizedException(), cancellationToken);
        return last is null ? null : (await reader.ToDtosAsync([last], cancellationToken))[0];
    }
}

// ---------- Подати заявку ----------

/// <summary>POST /api/verification</summary>
public sealed record SubmitVerificationCommand(string Text, IReadOnlyList<string> Links, IReadOnlyList<Guid> PhotoIds) : IRequest<VerificationRequestDto>;

public sealed class SubmitVerificationCommandValidator : AbstractValidator<SubmitVerificationCommand>
{
    public SubmitVerificationCommandValidator()
    {
        RuleFor(x => x.Text)
            .Must(t => t.Trim().Length >= VerificationConstraints.TextMinLength)
            .WithMessage($"Розкажіть докладніше: щонайменше {VerificationConstraints.TextMinLength} символів.")
            .MaximumLength(VerificationConstraints.TextMaxLength).WithMessage($"Не більше {VerificationConstraints.TextMaxLength} символів.");
        RuleFor(x => x.Links).NotNull().Must(l => l.Count <= VerificationConstraints.MaxLinks)
            .WithMessage($"Не більше {VerificationConstraints.MaxLinks} посилань.");
        RuleForEach(x => x.Links)
            .Must(l => string.IsNullOrWhiteSpace(l) || (l.Trim().Length <= VerificationConstraints.LinkMaxLength && VerificationRequest.IsHttpUrl(l.Trim())))
            .WithMessage("Вкажіть повну адресу, що починається з https://");
        RuleFor(x => x.PhotoIds).NotNull().Must(p => p.Distinct().Count() <= VerificationConstraints.MaxPhotos)
            .WithMessage($"Не більше {VerificationConstraints.MaxPhotos} фото.");
    }
}

internal sealed class SubmitVerificationCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, VerificationReader reader)
    : IRequestHandler<SubmitVerificationCommand, VerificationRequestDto>
{
    public async Task<VerificationRequestDto> Handle(SubmitVerificationCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        // умови перевіряє сервер: сховати форму в браузері — не захист
        var eligibility = await reader.GetEligibilityAsync(me, cancellationToken);
        if (!eligibility.CanApply)
        {
            throw new ConflictException(eligibility switch
            {
                { IsChef: true } => "Ви вже верифікований кухар.",
                { HasPending: true } => "Ваша заявка вже на розгляді.",
                { EmailConfirmed: false } => "Підтвердьте email, щоб подати заявку.",
                { RetryAt: not null } => $"Нову заявку можна подати через {VerificationConstraints.RetryDays} днів після відмови.",
                _ => $"Для заявки потрібно щонайменше {VerificationConstraints.RequiredRecipes} опубліковані рецепти.",
            });
        }

        var photoIds = request.PhotoIds.Distinct().ToList();
        if (photoIds.Count > 0 && await db.MediaFiles.CountAsync(m => photoIds.Contains(m.Id) && m.OwnerId == me, cancellationToken) != photoIds.Count)
        {
            throw new ValidationException([new ValidationFailure("PhotoIds", "Деякі фото не знайдено. Завантажте їх ще раз.")]);
        }

        var verification = VerificationRequest.Create(me, request.Text, request.Links, photoIds);
        db.VerificationRequests.Add(verification);
        await db.SaveChangesAsync(cancellationToken);
        return (await reader.ToDtosAsync([verification], cancellationToken))[0];
    }
}
