using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using MediatR;

namespace CulinarySocial.Application.Features.Recipes.GetRecipeForEdit;

/// <summary>Рецепт для редактора (/recipes/:id/edit) — лише автору.</summary>
public sealed record GetRecipeForEditQuery(Guid Id) : IRequest<RecipeEditorDto>;

internal sealed class GetRecipeForEditQueryHandler(ICurrentUser currentUser, RecipeEditorReader reader)
    : IRequestHandler<GetRecipeForEditQuery, RecipeEditorDto>
{
    public async Task<RecipeEditorDto> Handle(GetRecipeForEditQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await reader.LoadOwnedAsync(request.Id, userId, cancellationToken);
        return await reader.ToDtoAsync(recipe, userId, cancellationToken);
    }
}
