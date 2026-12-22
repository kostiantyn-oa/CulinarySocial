using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Domain.Assistant;
using FluentValidation;
using MediatR;

namespace CulinarySocial.Application.Features.Assistant;

public enum SubstituteReason
{
    Allergy,
    NotAvailable,
    Dislike,
}

/// <param name="Options">До трьох замін, які пройшли перевірку</param>
/// <param name="RejectedCount">Скільки пропозицій код відкинув (алерген, той самий або нелюбимий продукт)</param>
public sealed record SubstituteResultDto(
    AssistantMeta Meta, Guid RecipeIngredientId, string OriginalName, int Servings, IReadOnlyList<ReplacementDto> Options, int RejectedCount);

/// <summary>POST /api/assistant/substitute — замінити один інгредієнт.</summary>
public sealed record SubstituteCommand(Guid RecipeId, Guid RecipeIngredientId, SubstituteReason Reason) : IRequest<SubstituteResultDto>;

public sealed class SubstituteCommandValidator : AbstractValidator<SubstituteCommand>
{
    public SubstituteCommandValidator() => RuleFor(x => x.Reason).IsInEnum();
}

internal sealed class SubstituteCommandHandler(ICurrentUser currentUser, AssistantContext context, AssistantRunner runner)
    : IRequestHandler<SubstituteCommand, SubstituteResultDto>
{
    private const int MaxOptions = 3;

    private sealed record Answer(IReadOnlyList<AiReplacement>? Options);

    public async Task<SubstituteResultDto> Handle(SubstituteCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await context.LoadRecipeAsync(request.RecipeId, cancellationToken);
        var target = recipe.Ingredients.FirstOrDefault(i => i.RowId == request.RecipeIngredientId)
            ?? throw new NotFoundException("Інгредієнт рецепта не знайдено.");

        var eater = await context.LoadEaterAsync(me, cancellationToken);
        // Алергія саме на цей інгредієнт: уникаємо і його алергенів, навіть якщо їх немає в профілі
        var avoid = request.Reason == SubstituteReason.Allergy
            ? eater with { AllergenSlugs = eater.AllergenSlugs.Union(target.Facts.AllergenSlugs).ToList() }
            : eater;
        var catalog = await context.LoadCatalogAsync(cancellationToken);
        var units = await context.LoadUnitsAsync(cancellationToken);
        var disliked = await context.LoadDislikedAsync(me, cancellationToken);
        var checker = new ReplacementChecker(catalog, units, avoid);

        var prompt = new AiPrompt(
            AiRequestType.Substitute,
            Prompts.Substitute,
            AiJson.Write(new
            {
                Recipe = recipe.ToPayload(),
                Target = target.Number,
                Reason = request.Reason switch
                {
                    SubstituteReason.Allergy => "алергія на цей інгредієнт",
                    SubstituteReason.NotAvailable => "немає вдома",
                    _ => "не подобається смак",
                },
                AvoidAllergens = await context.LoadAllergenNamesAsync(avoid.AllergenSlugs, cancellationToken),
                Diets = avoid.Diets,
                Products = catalog.Products.Select(p => p.Name),
                Units = units.Select(u => u.Abbreviation),
            }),
            Prompts.SubstituteSchema);
        var cacheKey = CacheKeys.For(recipe, avoid, request.RecipeIngredientId, request.Reason);

        var answer = await runner.RunAsync<Answer>(me, prompt, cacheKey, a => a.Options?.Any(checker.IsUsable) == true, cancellationToken);

        var proposed = answer.Value.Options!.Where(checker.IsUsable).Take(MaxOptions).ToList();
        var options = proposed
            .Select(o => checker.Check(o, p => p.Id != target.IngredientId && !disliked.Contains(p.Id)))
            .OfType<ReplacementDto>()
            .DistinctBy(o => o.Name)
            .ToList();
        return new SubstituteResultDto(
            answer.Meta, target.RowId, target.Name, recipe.Servings, options, proposed.Count - options.Count);
    }
}
