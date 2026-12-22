using CulinarySocial.Application.Common.Exceptions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Features.Assistant.Common;
using CulinarySocial.Domain.Assistant;
using FluentValidation;
using MediatR;

namespace CulinarySocial.Application.Features.Assistant;

/// <param name="IsUser">true — питання користувача, false — відповідь помічника</param>
public sealed record ChatMessage(bool IsUser, string Text);

public sealed record AskResultDto(AssistantMeta Meta, string Answer);

/// <summary>
/// POST /api/assistant/ask — питання щодо рецепта. Історію надсилає браузер, код бере лише останні
/// шість повідомлень. Діалог не зберігається в БД і не кешується: відповідь залежить від розмови.
/// </summary>
public sealed record AskCommand(Guid RecipeId, string Question, IReadOnlyList<ChatMessage> History) : IRequest<AskResultDto>;

public sealed class AskCommandValidator : AbstractValidator<AskCommand>
{
    public const int QuestionMaxLength = 500;
    public const int AnswerMaxLength = 2000;

    public AskCommandValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("Напишіть питання.")
            .MaximumLength(QuestionMaxLength).WithMessage($"Не більше {QuestionMaxLength} символів.");
        RuleFor(x => x.History).NotNull();
        RuleForEach(x => x.History).Must(m => m is { Text.Length: > 0 and <= AnswerMaxLength }).WithMessage("Некоректна історія розмови.");
    }
}

internal sealed class AskCommandHandler(ICurrentUser currentUser, AssistantContext context, AssistantRunner runner)
    : IRequestHandler<AskCommand, AskResultDto>
{
    internal const int HistoryLimit = 6;

    private sealed record Reply(string? Answer);

    public async Task<AskResultDto> Handle(AskCommand request, CancellationToken cancellationToken)
    {
        var me = currentUser.UserId ?? throw new UnauthorizedException();
        var recipe = await context.LoadRecipeAsync(request.RecipeId, cancellationToken);
        var eater = await context.LoadEaterAsync(me, cancellationToken);

        var prompt = new AiPrompt(
            AiRequestType.Ask,
            Prompts.Ask,
            AiJson.Write(new
            {
                Recipe = recipe.ToPayload(),
                AvoidAllergens = await context.LoadAllergenNamesAsync(eater.AllergenSlugs, cancellationToken),
                Diets = eater.Diets,
                History = request.History.TakeLast(HistoryLimit).Select(m => new { From = m.IsUser ? "user" : "assistant", m.Text }),
                Question = request.Question.Trim(),
            }),
            Prompts.AskSchema);

        var reply = await runner.RunAsync<Reply>(
            me, prompt, cacheKey: null, r => r.Answer?.Trim().Length is > 0 and <= AskCommandValidator.AnswerMaxLength, cancellationToken);
        return new AskResultDto(reply.Meta, reply.Value.Answer!.Trim());
    }
}
