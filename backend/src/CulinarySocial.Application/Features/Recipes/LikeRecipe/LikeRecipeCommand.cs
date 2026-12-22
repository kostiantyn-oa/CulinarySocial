using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Recipes;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.LikeRecipe;

/// <summary>Стан після дії — фронтенд одразу підставляє актуальний лічильник.</summary>
public sealed record LikeStateDto(bool IsLiked, int LikesCount);

/// <summary>POST /api/recipes/{id}/like — ідемпотентно: повторний лайк нічого не змінює.</summary>
public sealed record LikeRecipeCommand(Guid RecipeId) : IRequest<LikeStateDto>;

/// <summary>DELETE /api/recipes/{id}/like</summary>
public sealed record UnlikeRecipeCommand(Guid RecipeId) : IRequest<LikeStateDto>;

internal sealed class LikeRecipeCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, RecipeCounters counters, TimeProvider timeProvider)
    : IRequestHandler<LikeRecipeCommand, LikeStateDto>, IRequestHandler<UnlikeRecipeCommand, LikeStateDto>
{
    public async Task<LikeStateDto> Handle(LikeRecipeCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (recipeId, _) = await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken);

        if (!await db.RecipeLikes.AnyAsync(l => l.UserId == me && l.RecipeId == recipeId, cancellationToken))
        {
            db.RecipeLikes.Add(new RecipeLike(me, recipeId, timeProvider.GetUtcNow()));
            await db.SaveChangesAsync(cancellationToken);
            await counters.RefreshLikesAsync(recipeId, cancellationToken);
        }

        return new LikeStateDto(true, await ReadCountAsync(recipeId, cancellationToken));
    }

    public async Task<LikeStateDto> Handle(UnlikeRecipeCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (recipeId, _) = await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken);

        var like = await db.RecipeLikes.FirstOrDefaultAsync(l => l.UserId == me && l.RecipeId == recipeId, cancellationToken);
        if (like is not null)
        {
            db.RecipeLikes.Remove(like);
            await db.SaveChangesAsync(cancellationToken);
            await counters.RefreshLikesAsync(recipeId, cancellationToken);
        }

        return new LikeStateDto(false, await ReadCountAsync(recipeId, cancellationToken));
    }

    private Task<int> ReadCountAsync(Guid recipeId, CancellationToken cancellationToken)
        => db.Recipes.AsNoTracking().Where(r => r.Id == recipeId).Select(r => r.LikesCount).FirstAsync(cancellationToken);
}
