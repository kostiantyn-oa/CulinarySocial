using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Users;
using FluentValidation;
using MediatR;

namespace CulinarySocial.Application.Features.Assistant;

/// <param name="Replacement">null — придатної заміни не знайшлося: ШІ не запропонував або код відкинув</param>
public sealed record AdaptedIngredientDto(Guid RecipeIngredientId, string OriginalName, ReplacementDto? Replacement);

/// <param name="Meta">null — ШІ не знадобився, бо рецепт уже підходить</param>
/// <param name="Notes">Що змінити в приготуванні загалом</param>
public sealed record DietAdaptResultDto(
    AssistantMeta? Meta, AdaptationDiet Diet, bool AlreadySuitable, int Servings, IReadOnlyList<AdaptedIngredientDto> Items, string? Notes);

/// <summary>
/// POST /api/assistant/diet-adapt. Код визначає за довідником, що не підходить, ШІ пропонує заміни
/// лише для цих інгредієнтів, код перевіряє їх тими самими правилами.
/// </summary>
public sealed record DietAdaptCommand(Guid RecipeId, AdaptationDiet Diet) : IRequest<DietAdaptResultDto>;

public sealed class DietAdaptCommandValidator : AbstractValidator<DietAdaptCommand>
{
    public DietAdaptCommandValidator() => RuleFor(x => x.Diet).IsInEnum();
}

internal sealed class DietAdaptCommandHandler(ICurrentUser currentUser, AssistantContext context, AssistantRunner runner)
    : IRequestHandler<DietAdaptCommand, DietAdaptResultDto>
{
    private const int MaxLighterItems = 3;
    private const int NotesMaxLength = 600;

    private sealed record Answer(IReadOnlyList<AnswerItem>? Items, string? Notes);
    private sealed record AnswerItem(int N, IReadOnlyList<AiReplacement>? Options);

    public async Task<DietAdaptResultDto> Handle(DietAdaptCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await context.LoadRecipeAsync(request.RecipeId, cancellationToken);
        var eater = await context.LoadEaterAsync(me, cancellationToken);
        if (request.Diet == AdaptationDiet.MyProfile && eater.IsEmpty)
        {
            throw new DomainException("Спершу вкажіть алергени або дієту в харчовому профілі.");
        }

        var isLighter = request.Diet == AdaptationDiet.Lighter;
        var unsuitable = isLighter
            ? []
            : recipe.Ingredients.Where(i => !DietRules.IsSuitable(request.Diet, i.Facts, eater)).ToList();
        if (!isLighter && unsuitable.Count == 0)
        {
            return new DietAdaptResultDto(null, request.Diet, true, recipe.Servings, [], null); // без запиту до ШІ
        }

        var catalog = await context.LoadCatalogAsync(cancellationToken);
        var units = await context.LoadUnitsAsync(cancellationToken);
        var checker = new ReplacementChecker(catalog, units, eater);

        var prompt = new AiPrompt(
            AiRequestType.DietAdapt,
            isLighter ? Prompts.Lighter : Prompts.DietAdapt,
            AiJson.Write(new
            {
                Recipe = recipe.ToPayload(),
                Goal = Goal(request.Diet),
                Replace = isLighter ? null : unsuitable.Select(i => i.Number),
                AvoidAllergens = await context.LoadAllergenNamesAsync(eater.AllergenSlugs, cancellationToken),
                Diets = eater.Diets,
                // придатні за дієтою продукти: ШІ не витрачає варіанти на те, що код усе одно відкине
                Products = catalog.Products
                    .Where(p => DietRules.IsSuitable(request.Diet, p.Facts, eater) && !DietRules.ContainsAllergen(p.Facts, eater))
                    .Select(p => p.Name),
                Units = units.Select(u => u.Abbreviation),
            }),
            Prompts.DietSchema);

        var allowed = (isLighter ? recipe.Ingredients : unsuitable).ToDictionary(i => i.Number);
        bool IsUsable(AnswerItem? item) => item is not null && allowed.ContainsKey(item.N) && item.Options?.Any(checker.IsUsable) == true;

        var answer = await runner.RunAsync<Answer>(
            me, prompt, CacheKeys.For(recipe, eater, request.Diet), a => a.Items?.Any(IsUsable) == true, cancellationToken);

        var byNumber = answer.Value.Items!.Where(IsUsable).DistinctBy(i => i.N).ToDictionary(i => i.N, i => i.Options!);
        // Легша: показуємо лише обране ШІ; інакше — усі непридатні, зокрема й ті, для яких заміни не знайшлося
        var targets = isLighter ? allowed.Values.Where(i => byNumber.ContainsKey(i.Number)).Take(MaxLighterItems).ToList() : unsuitable;
        var items = targets
            .Select(target => new AdaptedIngredientDto(
                target.RowId, target.Name, PickBest(byNumber.GetValueOrDefault(target.Number) ?? [], target, request.Diet, checker, eater)))
            .ToList();

        var notes = answer.Value.Notes?.Trim();
        return new DietAdaptResultDto(
            answer.Meta, request.Diet, false, recipe.Servings, items,
            string.IsNullOrEmpty(notes) ? null : notes.Length > NotesMaxLength ? notes[..NotesMaxLength] : notes);
    }

    /// <summary>Перший варіант із довідника, що пройшов перевірку; якщо таких немає — перший не з довідника (з попередженням).</summary>
    private static ReplacementDto? PickBest(
        IReadOnlyList<AiReplacement> options, ContextIngredient target, AdaptationDiet diet, ReplacementChecker checker, EaterProfile eater)
    {
        var passed = options
            .Select(o => checker.Check(o, p => p.Id != target.IngredientId && DietRules.IsSuitable(diet, p.Facts, eater)))
            .OfType<ReplacementDto>()
            .ToList();
        return passed.Find(o => o.IngredientId is not null) ?? passed.FirstOrDefault();
    }

    private static string Goal(AdaptationDiet diet) => diet switch
    {
        AdaptationDiet.Vegan => "веганська страва: без жодних продуктів тваринного походження",
        AdaptationDiet.Vegetarian => "вегетаріанська страва: без м'яса, риби та желатину",
        AdaptationDiet.GlutenFree => "страва без глютену",
        AdaptationDiet.LactoseFree => "страва без молока й лактози",
        AdaptationDiet.Lenten => "пісна страва: без м'яса, риби, молочного, яєць і меду",
        AdaptationDiet.Lighter => "легша страва",
        _ => "страва без алергенів зі списку avoidAllergens і відповідно до дієт зі списку diets",
    };
}
