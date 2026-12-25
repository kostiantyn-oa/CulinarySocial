using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Notifications;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Notifications;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Recipes.PublishRecipe;

/// <summary>Публікація: лише з підтвердженим email, щонайменше 1 інгредієнт і 1 крок (специфікація).</summary>
public sealed record PublishRecipeCommand(Guid Id) : IRequest<RecipeEditorDto>;

internal sealed class PublishRecipeCommandHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    RecipeEditorReader reader,
    TimeProvider timeProvider,
    Notifier notifier)
    : IRequestHandler<PublishRecipeCommand, RecipeEditorDto>
{
    public async Task<RecipeEditorDto> Handle(PublishRecipeCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await reader.LoadOwnedAsync(request.Id, userId, cancellationToken);

        var emailConfirmed = await db.Users.Where(u => u.Id == userId).Select(u => u.EmailConfirmed).FirstAsync(cancellationToken);
        if (!emailConfirmed)
        {
            throw new ForbiddenAccessException("Підтвердьте email, щоб публікувати рецепти. Лист можна надіслати повторно з банера вгорі сторінки.");
        }

        var isFirstPublication = !recipe.WasEverPublished;
        recipe.Publish(timeProvider.GetUtcNow()); // перевіряє інгредієнти й кроки (DomainException → 400)
        if (isFirstPublication)
        {
            await notifier.PublishedAsync(NotificationType.NewRecipe, recipe.Id, userId, cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);

        return await reader.ToDtoAsync(recipe, userId, cancellationToken);
    }
}
