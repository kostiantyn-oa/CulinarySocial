using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using MediatR;

namespace CulinarySocial.Application.Features.Recipes.CreateRecipe;

/// <summary>Нова чернетка (публікація — окремою дією).</summary>
public sealed record CreateRecipeCommand(SaveRecipeRequest Recipe) : IRequest<RecipeEditorDto>;

public sealed class CreateRecipeCommandValidator : AbstractValidator<CreateRecipeCommand>
{
    public CreateRecipeCommandValidator() => RuleFor(x => x.Recipe).NotNull().SetValidator(new SaveRecipeRequestValidator());
}

internal sealed class CreateRecipeCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    RecipeSlugGenerator slugGenerator,
    RecipeContentWriter writer,
    RecipeEditorReader reader)
    : IRequestHandler<CreateRecipeCommand, RecipeEditorDto>
{
    public async Task<RecipeEditorDto> Handle(CreateRecipeCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();

        var recipe = Recipe.CreateDraft(userId, request.Recipe.Title, slug: "draft");
        recipe.ChangeSlug(await slugGenerator.GenerateAsync(recipe.Title, recipe.Id, cancellationToken));
        await writer.ApplyAsync(recipe, request.Recipe, userId, cancellationToken);

        db.Recipes.Add(recipe);
        await db.SaveChangesAsync(cancellationToken);

        return await reader.ToDtoAsync(recipe, userId, cancellationToken);
    }
}
