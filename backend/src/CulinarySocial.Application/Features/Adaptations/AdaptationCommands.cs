using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Recipes.Common;
using CulinarySocial.Domain.Adaptations;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Features.Adaptations;

internal static class AdaptationRules
{
    public static void ValidTitle<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty().WithMessage("Вкажіть назву версії.")
            .MaximumLength(AdaptationConstraints.TitleMaxLength).WithMessage($"Не більше {AdaptationConstraints.TitleMaxLength} символів.");

    public static void ValidServings<T>(this IRuleBuilder<T, int> rule)
        => rule.InclusiveBetween(RecipeConstraints.MinServings, RecipeConstraints.MaxServings)
            .WithMessage($"Від {RecipeConstraints.MinServings} до {RecipeConstraints.MaxServings} порцій.");

    public static void ValidNotes<T>(this IRuleBuilder<T, string?> rule)
        => rule.MaximumLength(AdaptationConstraints.NotesMaxLength).WithMessage($"Не більше {AdaptationConstraints.NotesMaxLength} символів.");

    public static void ValidReplacements<T>(this IRuleBuilder<T, IReadOnlyList<ReplacementInput>> rule)
        => rule.NotNull().Must(list => list.Count <= RecipeConstraints.MaxIngredients).WithMessage("Забагато замін.");

    /// <summary>
    /// Рядок має належати цьому рецепту, а новий продукт — бути затвердженим у довіднику: лише тоді
    /// код знає його алергени. Те, що вже збережено у версії, повторно не перевіряється —
    /// інакше версію прихованого рецепта не вдалося б навіть перейменувати.
    /// </summary>
    public static async Task EnsureValidAsync(
        IApplicationDbContext db, Guid recipeId, IReadOnlyList<ReplacementInput> inputs, RecipeAdaptation? existing, CancellationToken cancellationToken)
    {
        var failures = new List<ValidationFailure>();

        var rowIds = inputs.Select(i => i.RecipeIngredientId)
            .Except(existing?.Replacements.Select(r => r.OriginalRecipeIngredientId).OfType<Guid>() ?? []).ToList();
        if (rowIds.Count > 0)
        {
            var found = await db.Recipes.Where(r => r.Id == recipeId)
                .SelectMany(r => r.IngredientGroups).SelectMany(g => g.Ingredients)
                .CountAsync(i => rowIds.Contains(i.Id), cancellationToken);
            if (found != rowIds.Count)
            {
                failures.Add(new ValidationFailure("Replacements", "Рецепт змінився: такого інгредієнта в ньому вже немає. Оновіть сторінку."));
            }
        }

        var ingredientIds = inputs.Select(i => i.IngredientId).Except(existing?.Replacements.Select(r => r.NewIngredientId) ?? []).ToList();
        if (ingredientIds.Count > 0
            && await db.Ingredients.CountAsync(i => ingredientIds.Contains(i.Id) && i.Status == IngredientStatus.Approved, cancellationToken) != ingredientIds.Count)
        {
            failures.Add(new ValidationFailure("Replacements", "Зберегти можна лише продукти з довідника."));
        }

        var unitIds = inputs.Select(i => i.UnitId).OfType<Guid>().Distinct().ToList();
        if (unitIds.Count > 0 && await db.Units.CountAsync(u => unitIds.Contains(u.Id), cancellationToken) != unitIds.Count)
        {
            failures.Add(new ValidationFailure("Replacements", "Невідома одиниця виміру."));
        }

        if (failures.Count > 0)
        {
            throw new ValidationException(failures);
        }
    }
}

// ---------- Створити ----------

/// <summary>POST /api/adaptations — зберегти результат помічника як «Мою версію».</summary>
/// <param name="Replacements">Кількості — на порції оригінального рецепта</param>
public sealed record CreateAdaptationCommand(
    Guid RecipeId, string Title, int Servings, string? Notes, IReadOnlyList<ReplacementInput> Replacements) : IRequest<AdaptationDetailDto>;

public sealed class CreateAdaptationCommandValidator : AbstractValidator<CreateAdaptationCommand>
{
    public CreateAdaptationCommandValidator()
    {
        RuleFor(x => x.Title).ValidTitle();
        RuleFor(x => x.Servings).ValidServings();
        RuleFor(x => x.Notes).ValidNotes();
        RuleFor(x => x.Replacements).ValidReplacements();
    }
}

internal sealed class CreateAdaptationCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, AdaptationReader reader)
    : IRequestHandler<CreateAdaptationCommand, AdaptationDetailDto>
{
    public async Task<AdaptationDetailDto> Handle(CreateAdaptationCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var (recipeId, _) = await PublicRecipes.GetAsync(db, request.RecipeId, cancellationToken);
        if (await db.RecipeAdaptations.CountAsync(a => a.UserId == me, cancellationToken) >= AdaptationConstraints.MaxPerUser)
        {
            throw new ConflictException($"Можна мати не більше {AdaptationConstraints.MaxPerUser} версій. Видаліть ті, що вже не потрібні.");
        }
        await AdaptationRules.EnsureValidAsync(db, recipeId, request.Replacements, null, cancellationToken);

        var recipe = await db.Recipes.AsNoTracking().Where(r => r.Id == recipeId)
            .Select(r => new { r.Version, r.Servings }).FirstAsync(cancellationToken);
        var adaptation = RecipeAdaptation.Create(
            me, recipeId, recipe.Version, recipe.Servings, request.Title, request.Servings, request.Notes, request.Replacements);
        db.RecipeAdaptations.Add(adaptation);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.BuildAsync(adaptation, cancellationToken);
    }
}

// ---------- Змінити ----------

/// <summary>PUT /api/adaptations/{id} — назва, порції, нотатки, заміни (список цілком).</summary>
/// <param name="Replacements">Кількості — на baseServings порцій версії</param>
/// <param name="AcceptOriginal">Користувач переглянув зміни оригіналу — прибрати позначку «Оригінальний рецепт змінено»</param>
public sealed record UpdateAdaptationCommand(
    Guid Id, string Title, int Servings, string? Notes, IReadOnlyList<ReplacementInput> Replacements, bool AcceptOriginal) : IRequest<AdaptationDetailDto>;

public sealed class UpdateAdaptationCommandValidator : AbstractValidator<UpdateAdaptationCommand>
{
    public UpdateAdaptationCommandValidator()
    {
        RuleFor(x => x.Title).ValidTitle();
        RuleFor(x => x.Servings).ValidServings();
        RuleFor(x => x.Notes).ValidNotes();
        RuleFor(x => x.Replacements).ValidReplacements();
    }
}

internal sealed class UpdateAdaptationCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, AdaptationReader reader)
    : IRequestHandler<UpdateAdaptationCommand, AdaptationDetailDto>
{
    public async Task<AdaptationDetailDto> Handle(UpdateAdaptationCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var adaptation = await reader.GetOwnedAsync(request.Id, me, cancellationToken);
        await AdaptationRules.EnsureValidAsync(db, adaptation.RecipeId, request.Replacements, adaptation, cancellationToken);

        if (request.AcceptOriginal)
        {
            var version = await db.Recipes.Where(r => r.Id == adaptation.RecipeId).Select(r => (int?)r.Version).FirstOrDefaultAsync(cancellationToken);
            adaptation.AcceptOriginal(version ?? adaptation.BaseRecipeVersion);
        }
        adaptation.Update(request.Title, request.Servings, request.Notes, request.Replacements);
        await db.SaveChangesAsync(cancellationToken);
        return await reader.BuildAsync(adaptation, cancellationToken);
    }
}

// ---------- Видалити ----------

/// <summary>DELETE /api/adaptations/{id} — з відгуку зникає лише позначка «Адаптовано», сам відгук лишається.</summary>
public sealed record DeleteAdaptationCommand(Guid Id) : IRequest;

internal sealed class DeleteAdaptationCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, AdaptationReader reader)
    : IRequestHandler<DeleteAdaptationCommand>
{
    public async Task Handle(DeleteAdaptationCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        db.RecipeAdaptations.Remove(await reader.GetOwnedAsync(request.Id, me, cancellationToken));
        await db.SaveChangesAsync(cancellationToken);
    }
}
