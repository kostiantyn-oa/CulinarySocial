using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Collections;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Collections;

internal static class CollectionRules
{
    public static void ValidName<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty().WithMessage("Вкажіть назву колекції.")
            .MaximumLength(CollectionConstraints.NameMaxLength).WithMessage($"Не більше {CollectionConstraints.NameMaxLength} символів.");

    public static void ValidDescription<T>(this IRuleBuilder<T, string?> rule)
        => rule.MaximumLength(CollectionConstraints.DescriptionMaxLength)
            .WithMessage($"Не більше {CollectionConstraints.DescriptionMaxLength} символів.");

    public static async Task EnsureOwnCoverAsync(IApplicationDbContext db, Guid userId, Guid? coverId, CancellationToken cancellationToken)
    {
        if (coverId is not null && !await db.MediaFiles.AnyAsync(m => m.Id == coverId && m.OwnerId == userId, cancellationToken))
        {
            throw new ValidationException([new ValidationFailure("CoverId", "Фото не знайдено. Завантажте його ще раз.")]);
        }
    }
}

// ---------- Створити / змінити / видалити ----------

/// <summary>POST /api/collections</summary>
public sealed record CreateCollectionCommand(string Name, string? Description, Guid? CoverId, bool IsPublic) : IRequest<CollectionSummaryDto>;

public sealed class CreateCollectionCommandValidator : AbstractValidator<CreateCollectionCommand>
{
    public CreateCollectionCommandValidator()
    {
        RuleFor(x => x.Name).ValidName();
        RuleFor(x => x.Description).ValidDescription();
    }
}

internal sealed class CreateCollectionCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, CollectionReader reader)
    : IRequestHandler<CreateCollectionCommand, CollectionSummaryDto>
{
    public async Task<CollectionSummaryDto> Handle(CreateCollectionCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        if (await db.Collections.CountAsync(c => c.UserId == me, cancellationToken) >= CollectionConstraints.MaxPerUser)
        {
            throw new ConflictException($"Можна мати не більше {CollectionConstraints.MaxPerUser} колекцій.");
        }
        await CollectionRules.EnsureOwnCoverAsync(db, me, request.CoverId, cancellationToken);

        var collection = Collection.Create(me, request.Name, request.Description, request.CoverId, request.IsPublic);
        db.Collections.Add(collection);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.BuildAsync(collection, cancellationToken);
    }
}

/// <summary>PUT /api/collections/{id} — «Збережене» не перейменовується, решту змінити можна.</summary>
public sealed record UpdateCollectionCommand(Guid Id, string Name, string? Description, Guid? CoverId, bool IsPublic)
    : IRequest<CollectionSummaryDto>;

public sealed class UpdateCollectionCommandValidator : AbstractValidator<UpdateCollectionCommand>
{
    public UpdateCollectionCommandValidator()
    {
        RuleFor(x => x.Name).ValidName();
        RuleFor(x => x.Description).ValidDescription();
    }
}

internal sealed class UpdateCollectionCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, CollectionReader reader)
    : IRequestHandler<UpdateCollectionCommand, CollectionSummaryDto>
{
    public async Task<CollectionSummaryDto> Handle(UpdateCollectionCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var collection = await reader.GetOwnedAsync(request.Id, me, cancellationToken);
        await CollectionRules.EnsureOwnCoverAsync(db, me, request.CoverId, cancellationToken);

        collection.Update(request.Name, request.Description, request.CoverId, request.IsPublic);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.BuildAsync(collection, cancellationToken);
    }
}

/// <summary>DELETE /api/collections/{id} — самі рецепти лишаються, лічильники збережень перераховуються.</summary>
public sealed record DeleteCollectionCommand(Guid Id) : IRequest;

internal sealed class DeleteCollectionCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, CollectionReader reader, RecipeCounters counters)
    : IRequestHandler<DeleteCollectionCommand>
{
    public async Task Handle(DeleteCollectionCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var collection = await reader.GetOwnedAsync(request.Id, me, cancellationToken);
        collection.EnsureCanBeDeleted();

        var recipeIds = await db.CollectionRecipes.Where(x => x.CollectionId == collection.Id).Select(x => x.RecipeId)
            .ToListAsync(cancellationToken);
        db.Collections.Remove(collection); // рядки CollectionRecipes видалить каскад
        await db.SaveChangesAsync(cancellationToken);
        await counters.RefreshSavesAsync(recipeIds, cancellationToken);
    }
}

// ---------- Рецепт у колекції ----------

/// <summary>POST /api/collections/{id}/recipes/{recipeId} — ідемпотентно.</summary>
public sealed record AddRecipeToCollectionCommand(Guid CollectionId, Guid RecipeId) : IRequest<SaveStateDto>;

/// <summary>DELETE /api/collections/{id}/recipes/{recipeId} — працює і для рецепта, який автор уже приховав.</summary>
public sealed record RemoveRecipeFromCollectionCommand(Guid CollectionId, Guid RecipeId) : IRequest<SaveStateDto>;

internal sealed class CollectionRecipeCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, CollectionReader reader, RecipeCounters counters, TimeProvider timeProvider)
    : IRequestHandler<AddRecipeToCollectionCommand, SaveStateDto>, IRequestHandler<RemoveRecipeFromCollectionCommand, SaveStateDto>
{
    public async Task<SaveStateDto> Handle(AddRecipeToCollectionCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var collection = await reader.GetOwnedAsync(request.CollectionId, me, cancellationToken);
        var (recipeId, _) = await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken);

        if (!await db.CollectionRecipes.AnyAsync(x => x.CollectionId == collection.Id && x.RecipeId == recipeId, cancellationToken))
        {
            db.CollectionRecipes.Add(new CollectionRecipe(collection.Id, recipeId, timeProvider.GetUtcNow()));
            await db.SaveChangesAsync(cancellationToken);
            await counters.RefreshSavesAsync([recipeId], cancellationToken);
        }
        return await GetStateAsync(recipeId, me, cancellationToken);
    }

    public async Task<SaveStateDto> Handle(RemoveRecipeFromCollectionCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var collection = await reader.GetOwnedAsync(request.CollectionId, me, cancellationToken);

        var row = await db.CollectionRecipes
            .FirstOrDefaultAsync(x => x.CollectionId == collection.Id && x.RecipeId == request.RecipeId, cancellationToken);
        if (row is not null)
        {
            db.CollectionRecipes.Remove(row);
            await db.SaveChangesAsync(cancellationToken);
            await counters.RefreshSavesAsync([request.RecipeId], cancellationToken);
        }
        return await GetStateAsync(request.RecipeId, me, cancellationToken);
    }

    private async Task<SaveStateDto> GetStateAsync(Guid recipeId, Guid userId, CancellationToken cancellationToken)
        => new(
            await db.CollectionRecipes.AnyAsync(
                x => x.RecipeId == recipeId && db.Collections.Any(c => c.Id == x.CollectionId && c.UserId == userId), cancellationToken),
            await db.Recipes.AsNoTracking().Where(r => r.Id == recipeId).Select(r => r.SavesCount).FirstOrDefaultAsync(cancellationToken));
}
