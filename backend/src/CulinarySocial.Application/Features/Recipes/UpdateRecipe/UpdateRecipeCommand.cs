using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using FluentValidation;
using MediatR;

namespace CulinarySocial.Application.Features.Recipes.UpdateRecipe;

/// <summary>Збереження змін (і автозбереження чернетки). Опублікований рецепт отримує нову версію.</summary>
public sealed record UpdateRecipeCommand(Guid Id, SaveRecipeRequest Recipe) : IRequest<RecipeEditorDto>;

public sealed class UpdateRecipeCommandValidator : AbstractValidator<UpdateRecipeCommand>
{
    public UpdateRecipeCommandValidator() => RuleFor(x => x.Recipe).NotNull().SetValidator(new SaveRecipeRequestValidator());
}

internal sealed class UpdateRecipeCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    RecipeContentWriter writer,
    RecipeEditorReader reader)
    : IRequestHandler<UpdateRecipeCommand, RecipeEditorDto>
{
    public async Task<RecipeEditorDto> Handle(UpdateRecipeCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await reader.LoadOwnedAsync(request.Id, userId, cancellationToken);

        await writer.ApplyAsync(recipe, request.Recipe, userId, cancellationToken);
        recipe.MarkEdited();
        await db.SaveChangesAsync(cancellationToken);

        return await reader.ToDtoAsync(recipe, userId, cancellationToken);
    }
}
