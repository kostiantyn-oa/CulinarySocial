using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Dictionaries;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Dictionaries.SuggestIngredient;

/// <summary>Автор рецепта пропонує інгредієнт, якого немає в довіднику.</summary>
public sealed record SuggestIngredientCommand(string Name) : IRequest<SuggestIngredientResult>;

/// <param name="AlreadyExists">true — такий інгредієнт уже є (затверджений чи на модерації), новий не створено</param>
public sealed record SuggestIngredientResult(IngredientDto Ingredient, bool AlreadyExists);

public sealed class SuggestIngredientCommandValidator : AbstractValidator<SuggestIngredientCommand>
{
    public SuggestIngredientCommandValidator()
        => RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Вкажіть назву інгредієнта.")
            .Must(n => n.Trim().Length >= 2).WithMessage("Назва — щонайменше 2 символи.")
            .MaximumLength(DictionaryConstraints.NameMaxLength).WithMessage($"Назва — не більше {DictionaryConstraints.NameMaxLength} символів.")
            .Must(n => n.Any(char.IsLetter)).WithMessage("Назва має містити літери.");
}

/// <summary>
/// Не плодимо дублікати: якщо назва (без урахування регістру) збігається з наявним інгредієнтом
/// або його синонімом — повертаємо наявний. Ліміт відкритих пропозицій захищає чергу модерації від спаму.
/// </summary>
internal sealed class SuggestIngredientCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<SuggestIngredientCommand, SuggestIngredientResult>
{
    public const int MaxPendingPerUser = 20;

    public async Task<SuggestIngredientResult> Handle(SuggestIngredientCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var name = Ingredient.NormalizeName(request.Name);
        var lower = name.ToLowerInvariant();

        var existing = await db.Ingredients
            .AsNoTracking()
            .Include(i => i.Allergens)
            .Where(i => i.Name.ToLower() == lower || i.Synonyms.Contains(lower))
            .OrderBy(i => i.Status == IngredientStatus.Approved ? 0 : 1)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null)
        {
            if (existing.Status == IngredientStatus.Rejected)
            {
                throw new ConflictException($"Інгредієнт «{existing.Name}» уже відхилено модератором.");
            }

            if (existing is { Status: IngredientStatus.Merged, MergedIntoId: { } targetId })
            {
                existing = await db.Ingredients.AsNoTracking().Include(i => i.Allergens)
                    .FirstAsync(i => i.Id == targetId, cancellationToken);
            }

            return new SuggestIngredientResult(ToDto(existing), AlreadyExists: true);
        }

        var pending = await db.Ingredients.CountAsync(
            i => i.SuggestedByUserId == userId && i.Status == IngredientStatus.Pending, cancellationToken);
        if (pending >= MaxPendingPerUser)
        {
            throw new ConflictException($"У вас уже {pending} пропозицій на модерації. Дочекайтеся рішення модератора.");
        }

        var suggestion = Ingredient.Suggest(name, userId);
        db.Ingredients.Add(suggestion);
        await db.SaveChangesAsync(cancellationToken);

        return new SuggestIngredientResult(ToDto(suggestion), AlreadyExists: false);
    }

    private static IngredientDto ToDto(Ingredient i) => new(
        i.Id, i.Name, i.CategoryId, i.IsVegan, i.IsVegetarian, i.IsBasic, i.Status,
        i.Allergens.OrderBy(a => a.SortOrder).Select(a => a.Slug).ToList());
}
