using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Dictionaries;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Users;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Me;

/// <summary>Харчовий профіль — завжди приватний (специфікація). Нелюбимі інгредієнти — з назвами для чипів.</summary>
public sealed record DietProfileDto(
    IReadOnlyList<Guid> AllergenIds,
    IReadOnlyList<Diet> Diets,
    IReadOnlyList<IngredientDto> DislikedIngredients);

public sealed record GetDietProfileQuery : IRequest<DietProfileDto>;

public sealed record UpdateDietProfileCommand(
    IReadOnlyList<Guid>? AllergenIds,
    IReadOnlyList<Diet>? Diets,
    IReadOnlyList<Guid>? DislikedIngredientIds) : IRequest<DietProfileDto>;

public sealed class UpdateDietProfileCommandValidator : AbstractValidator<UpdateDietProfileCommand>
{
    public UpdateDietProfileCommandValidator()
    {
        RuleForEach(x => x.Diets).IsInEnum();
        RuleFor(x => x.DislikedIngredientIds)
            .Must(ids => ids is null || ids.Distinct().Count() <= UserConstraints.MaxDislikedIngredients)
            .WithMessage($"Не більше {UserConstraints.MaxDislikedIngredients} інгредієнтів.");
    }
}

internal sealed class DietProfileReader(IApplicationDbContext db)
{
    public async Task<User> LoadAsync(Guid userId, CancellationToken cancellationToken)
        => await db.Users
            .Include(u => u.Allergens)
            .Include(u => u.Diets)
            .Include(u => u.DislikedIngredients)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new UnauthorizedException();

    public async Task<DietProfileDto> ToDtoAsync(User user, CancellationToken cancellationToken)
    {
        var ingredientIds = user.DislikedIngredients.Select(i => i.IngredientId).ToList();
        var ingredients = await db.Ingredients.AsNoTracking()
            .Where(i => ingredientIds.Contains(i.Id))
            .OrderBy(i => i.Name)
            .Select(i => new IngredientDto(
                i.Id, i.Name, i.CategoryId, i.IsVegan, i.IsVegetarian, i.IsBasic, i.Status,
                i.Allergens.OrderBy(a => a.SortOrder).Select(a => a.Slug).ToList(), null))
            .ToListAsync(cancellationToken);

        return new DietProfileDto(
            user.Allergens.Select(a => a.AllergenId).ToList(),
            user.Diets.Select(d => d.Diet).Order().ToList(),
            ingredients);
    }
}

internal sealed class GetDietProfileQueryHandler(ICurrentUser currentUser, DietProfileReader reader)
    : IRequestHandler<GetDietProfileQuery, DietProfileDto>
{
    public async Task<DietProfileDto> Handle(GetDietProfileQuery request, CancellationToken cancellationToken)
    {
        var user = await reader.LoadAsync(currentUser.UserId ?? throw new UnauthorizedException(), cancellationToken);
        return await reader.ToDtoAsync(user, cancellationToken);
    }
}

internal sealed class UpdateDietProfileCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, DietProfileReader reader)
    : IRequestHandler<UpdateDietProfileCommand, DietProfileDto>
{
    public async Task<DietProfileDto> Handle(UpdateDietProfileCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var user = await reader.LoadAsync(userId, cancellationToken);

        var allergenIds = (request.AllergenIds ?? []).Distinct().ToList();
        var ingredientIds = (request.DislikedIngredientIds ?? []).Distinct().ToList();

        var failures = new List<ValidationFailure>();
        if (allergenIds.Count > 0 && await db.Allergens.CountAsync(a => allergenIds.Contains(a.Id), cancellationToken) != allergenIds.Count)
        {
            failures.Add(new ValidationFailure(nameof(UpdateDietProfileCommand.AllergenIds), "Невідомий алерген."));
        }
        if (ingredientIds.Count > 0
            && await db.Ingredients.CountAsync(
                i => ingredientIds.Contains(i.Id)
                    && (i.Status == IngredientStatus.Approved || (i.Status == IngredientStatus.Pending && i.SuggestedByUserId == userId)),
                cancellationToken) != ingredientIds.Count)
        {
            failures.Add(new ValidationFailure(nameof(UpdateDietProfileCommand.DislikedIngredientIds), "Деякі інгредієнти недоступні."));
        }
        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }

        user.SetDietProfile(allergenIds, request.Diets ?? [], ingredientIds);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.ToDtoAsync(user, cancellationToken);
    }
}
