using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Recipes;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.SetSignature;

/// <param name="Count">Скільки фірмових рецептів у кухаря тепер</param>
public sealed record SignatureStateDto(bool IsSignature, int Count, int Max);

/// <summary>
/// PUT /api/recipes/{id}/signature — «Фірмовий» (лише кухар, до 5 своїх опублікованих рецептів).
/// Версія рецепта не змінюється: сама страва та сама, тож «Мої версії» не позначаються застарілими.
/// </summary>
public sealed record SetSignatureCommand(Guid RecipeId, bool IsSignature) : IRequest<SignatureStateDto>;

internal sealed class SetSignatureCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<SetSignatureCommand, SignatureStateDto>
{
    public async Task<SignatureStateDto> Handle(SetSignatureCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await db.Recipes.FirstOrDefaultAsync(r => r.Id == request.RecipeId, cancellationToken)
            ?? throw new NotFoundException("Рецепт не знайдено.");
        if (!recipe.IsOwnedBy(me))
        {
            throw new ForbiddenAccessException("Позначити фірмовим можна лише власний рецепт.");
        }

        var others = await db.Recipes.CountAsync(r => r.AuthorId == me && r.IsSignature && r.Id != recipe.Id, cancellationToken);
        if (request.IsSignature && !recipe.IsSignature)
        {
            if (recipe.Status != RecipeStatus.Published)
            {
                throw new DomainException("Фірмовим може бути лише опублікований рецепт.");
            }
            if (others >= RecipeConstraints.MaxSignatureRecipes)
            {
                throw new ConflictException($"Фірмових рецептів може бути до {RecipeConstraints.MaxSignatureRecipes}. Спершу зніміть позначку з іншого.");
            }
        }

        recipe.SetSignature(request.IsSignature);
        await db.SaveChangesAsync(cancellationToken);
        return new SignatureStateDto(recipe.IsSignature, others + (recipe.IsSignature ? 1 : 0), RecipeConstraints.MaxSignatureRecipes);
    }
}
