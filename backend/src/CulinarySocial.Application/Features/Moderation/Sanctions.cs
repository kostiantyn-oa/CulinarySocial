using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Moderation;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Moderation;

public sealed record SanctionDto(SanctionType Type, DateTimeOffset? Until, string Reason, string? ModeratorName, DateTimeOffset CreatedAt);

/// <param name="Sanctions">Уся історія, новіші першими</param>
public sealed record ModerationUserDto(
    AuthorSummaryDto User, bool IsBlocked, DateTimeOffset? BlockedUntil, string? BlockReason, bool CanSanction, IReadOnlyList<SanctionDto> Sanctions);

/// <summary>GET /api/moderation/users/{id}</summary>
public sealed record GetModerationUserQuery(Guid Id) : IRequest<ModerationUserDto>;

/// <summary>POST /api/moderation/users/{id}/sanctions</summary>
public sealed record SanctionUserCommand(Guid Id, SanctionInput Sanction, string? Reason) : IRequest<ModerationUserDto>;

/// <summary>POST /api/moderation/users/{id}/unblock</summary>
public sealed record UnblockUserCommand(Guid Id, string? Reason) : IRequest<ModerationUserDto>;

public sealed class SanctionInputValidator : AbstractValidator<SanctionInput>
{
    public SanctionInputValidator()
    {
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Days)
            .NotNull().WithMessage("Вкажіть, на скільки днів.")
            .InclusiveBetween(1, ModerationConstraints.MaxBlockDays).WithMessage($"Від 1 до {ModerationConstraints.MaxBlockDays} днів.")
            .When(x => x.Type == SanctionType.TemporaryBlock);
        RuleFor(x => x.Days).Null().When(x => x.Type != SanctionType.TemporaryBlock);
    }
}

public sealed class SanctionUserCommandValidator : AbstractValidator<SanctionUserCommand>
{
    public SanctionUserCommandValidator()
    {
        RuleFor(x => x.Sanction).NotNull().WithMessage("Оберіть санкцію.").SetValidator(new SanctionInputValidator());
        RuleFor(x => x.Reason).ValidReason();
    }
}

public sealed class UnblockUserCommandValidator : AbstractValidator<UnblockUserCommand>
{
    public UnblockUserCommandValidator() => RuleFor(x => x.Reason).ValidReason(_ => false);
}

internal sealed class SanctionsHandler(IApplicationDbContext db, Moderator moderator, RecipeCardLoader loader, TimeProvider timeProvider)
    : IRequestHandler<GetModerationUserQuery, ModerationUserDto>, IRequestHandler<SanctionUserCommand, ModerationUserDto>, IRequestHandler<UnblockUserCommand, ModerationUserDto>
{
    public async Task<ModerationUserDto> Handle(GetModerationUserQuery request, CancellationToken cancellationToken)
        => await BuildAsync(await LoadAsync(request.Id, cancellationToken), cancellationToken);

    public async Task<ModerationUserDto> Handle(SanctionUserCommand request, CancellationToken cancellationToken)
    {
        var user = await LoadAsync(request.Id, cancellationToken);
        await moderator.SanctionAsync(user, request.Sanction, request.Reason!.Trim(), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return await BuildAsync(user, cancellationToken);
    }

    public async Task<ModerationUserDto> Handle(UnblockUserCommand request, CancellationToken cancellationToken)
    {
        var user = await LoadAsync(request.Id, cancellationToken);
        moderator.Unblock(user, request.Reason);
        await db.SaveChangesAsync(cancellationToken);
        return await BuildAsync(user, cancellationToken);
    }

    private async Task<Domain.Users.User> LoadAsync(Guid id, CancellationToken cancellationToken)
        => await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Id == id, cancellationToken)
            ?? throw new NotFoundException("Користувача не знайдено.");

    private async Task<ModerationUserDto> BuildAsync(Domain.Users.User user, CancellationToken cancellationToken)
    {
        var sanctions = await db.UserSanctions.AsNoTracking().Where(s => s.UserId == user.Id)
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id).ToListAsync(cancellationToken);
        var people = await loader.LoadAuthorsAsync(sanctions.Select(s => s.ModeratorId).Append(user.Id).Distinct().ToList(), cancellationToken);
        var isBlocked = user.IsBlocked(timeProvider.GetUtcNow());
        return new ModerationUserDto(
            people[user.Id], isBlocked, isBlocked ? user.BlockedUntil : null, isBlocked ? user.BlockReason : null, moderator.CanSanction(user),
            sanctions.Select(s => new SanctionDto(s.Type, s.Until, s.Reason, people.GetValueOrDefault(s.ModeratorId)?.DisplayName, s.CreatedAt)).ToList());
    }
}
