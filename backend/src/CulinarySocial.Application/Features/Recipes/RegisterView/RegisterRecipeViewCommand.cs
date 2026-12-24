using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Time;
using CulinarySocial.Application.Features.Recipes.Common;
using MediatR;

namespace CulinarySocial.Application.Features.Recipes.RegisterView;

/// <summary>
/// POST /api/recipes/{id}/view — перегляд сторінки рецепта. «Раз на день» стежить браузер, тож сервер
/// не зберігає ні IP, ні іншого сліду відвідувача. Свої перегляди автору не рахуються.
/// </summary>
public sealed record RegisterRecipeViewCommand(Guid RecipeId) : IRequest;

internal sealed class RegisterRecipeViewCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, IRecipeStatsStore stats, TimeProvider timeProvider)
    : IRequestHandler<RegisterRecipeViewCommand>
{
    public async Task Handle(RegisterRecipeViewCommand request, CancellationToken cancellationToken)
    {
        var (recipeId, authorId) = await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken);
        if (authorId != currentUser.UserId)
        {
            await stats.AddViewAsync(recipeId, KyivTime.DateOf(timeProvider.GetUtcNow()), cancellationToken);
        }
    }
}
