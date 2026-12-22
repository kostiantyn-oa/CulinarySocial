using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Recipes;
using FluentValidation;
using MediatR;

namespace CulinarySocial.Application.Features.Assistant;

public sealed record ScalingTipsResultDto(AssistantMeta Meta, int BaseServings, int Servings, IReadOnlyList<string> Tips);

/// <summary>
/// POST /api/assistant/scaling-tips. Кількості перераховує код (QuantityScaler);
/// ШІ додає лише те, чого формулою не порахуєш: форма, час випікання, спеції.
/// </summary>
public sealed record ScalingTipsCommand(Guid RecipeId, int Servings) : IRequest<ScalingTipsResultDto>;

public sealed class ScalingTipsCommandValidator : AbstractValidator<ScalingTipsCommand>
{
    public ScalingTipsCommandValidator()
        => RuleFor(x => x.Servings).InclusiveBetween(RecipeConstraints.MinServings, RecipeConstraints.MaxServings);
}

internal sealed class ScalingTipsCommandHandler(ICurrentUser currentUser, AssistantContext context, AssistantRunner runner)
    : IRequestHandler<ScalingTipsCommand, ScalingTipsResultDto>
{
    private const int MaxTips = 5;
    private const int TipMaxLength = 500;

    private sealed record Answer(IReadOnlyList<string>? Tips);

    public async Task<ScalingTipsResultDto> Handle(ScalingTipsCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await context.LoadRecipeAsync(request.RecipeId, cancellationToken);
        if (request.Servings == recipe.Servings)
        {
            throw new DomainException($"Рецепт і так на {recipe.Servings} порц. Оберіть іншу кількість.");
        }

        var prompt = new AiPrompt(
            AiRequestType.ScalingTips,
            Prompts.ScalingTips,
            AiJson.Write(new { Recipe = recipe.ToPayload(), TargetServings = request.Servings }),
            Prompts.TipsSchema);
        static bool IsUsable(string? tip) => !string.IsNullOrWhiteSpace(tip) && tip.Length <= TipMaxLength;

        // Поради не залежать від людини — кеш спільний для всіх
        var answer = await runner.RunAsync<Answer>(
            me, prompt, CacheKeys.For(recipe, null, request.Servings), a => a.Tips?.Any(IsUsable) == true, cancellationToken);
        return new ScalingTipsResultDto(
            answer.Meta, recipe.Servings, request.Servings, answer.Value.Tips!.Where(IsUsable).Take(MaxTips).Select(t => t.Trim()).ToList());
    }
}
