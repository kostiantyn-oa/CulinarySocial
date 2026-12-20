using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.DeleteRecipe;

/// <summary>
/// М'яке видалення: рецепт зникає з сайту (фільтр DeletedAt), але рядок лишається —
/// відгуки, адаптації й журнал модерації не втрачають посилання.
/// </summary>
public sealed record DeleteRecipeCommand(Guid Id) : IRequest;

internal sealed class DeleteRecipeCommandHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<DeleteRecipeCommand>
{
    public async Task Handle(DeleteRecipeCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await db.Recipes.FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException("Рецепт", request.Id);

        if (!recipe.IsOwnedBy(userId))
        {
            throw new ForbiddenAccessException("Видалити рецепт може лише його автор.");
        }

        db.Recipes.Remove(recipe); // interceptor перетворить на DeletedAt = now
        await db.SaveChangesAsync(cancellationToken);
    }
}
