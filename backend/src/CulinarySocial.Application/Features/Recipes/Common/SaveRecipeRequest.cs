using CulinarySocial.Application.Common.Text;
using CulinarySocial.Domain.Recipes;
using FluentValidation;

namespace CulinarySocial.Application.Features.Recipes.Common;

/// <summary>Рецепт з редактора цілком (і для створення, і для автозбереження).</summary>
public sealed record SaveRecipeRequest
{
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public Guid? CoverId { get; init; }
    public Guid? CuisineId { get; init; }
    public Guid? CategoryId { get; init; }
    public Difficulty Difficulty { get; init; } = Difficulty.Easy;
    public int? PrepMinutes { get; init; }
    public int? CookMinutes { get; init; }
    public int Servings { get; init; } = 2;
    public string? VideoUrl { get; init; }
    public string? TipsHtml { get; init; }
    public string? StoryHtml { get; init; }
    public IReadOnlyList<Guid> GalleryIds { get; init; } = [];
    public IReadOnlyList<Guid> TagIds { get; init; } = [];
    public IReadOnlyList<IngredientGroupRequest> IngredientGroups { get; init; } = [];
    public IReadOnlyList<StepRequest> Steps { get; init; } = [];
}

/// <param name="Id">null — нова група; інакше id наявної (з відповіді попереднього збереження)</param>
public sealed record IngredientGroupRequest(Guid? Id, string? Title, IReadOnlyList<RecipeIngredientRequest> Ingredients);

/// <param name="Amount">null — «за смаком» (тоді й UnitId = null)</param>
public sealed record RecipeIngredientRequest(
    Guid? Id, Guid IngredientId, decimal? Amount, Guid? UnitId, string? Note, bool IsOptional, bool IsMain);

public sealed record StepRequest(Guid? Id, string Text, Guid? ImageId, int? TimerSeconds);

/// <summary>Ті самі правила, що в домені, але з помилками по полях — форма покаже їх біля потрібного поля.</summary>
public sealed class SaveRecipeRequestValidator : AbstractValidator<SaveRecipeRequest>
{
    public SaveRecipeRequestValidator()
    {
        RuleFor(x => x.Title).Cascade(CascadeMode.Stop)
            .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Вкажіть назву рецепта.")
            .MaximumLength(RecipeConstraints.TitleMaxLength).WithMessage($"Назва — не більше {RecipeConstraints.TitleMaxLength} символів.");
        RuleFor(x => x.Description).MaximumLength(RecipeConstraints.DescriptionMaxLength)
            .WithMessage($"Опис — не більше {RecipeConstraints.DescriptionMaxLength} символів.");
        RuleFor(x => x.Servings).InclusiveBetween(RecipeConstraints.MinServings, RecipeConstraints.MaxServings)
            .WithMessage($"Порцій — від {RecipeConstraints.MinServings} до {RecipeConstraints.MaxServings}.");
        RuleFor(x => x.PrepMinutes).InclusiveBetween(0, RecipeConstraints.MaxMinutes).When(x => x.PrepMinutes.HasValue)
            .WithMessage("Час — від 0 до 10 080 хвилин.");
        RuleFor(x => x.CookMinutes).InclusiveBetween(0, RecipeConstraints.MaxMinutes).When(x => x.CookMinutes.HasValue)
            .WithMessage("Час — від 0 до 10 080 хвилин.");
        RuleFor(x => x.Difficulty).IsInEnum();
        RuleFor(x => x.VideoUrl).Must(url => YouTubeUrl.TryGetVideoId(url, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.VideoUrl))
            .WithMessage("Вкажіть посилання на відео YouTube.");
        RuleFor(x => x.TipsHtml).MaximumLength(RecipeConstraints.HtmlMaxLength).WithMessage("Текст задовгий.");
        RuleFor(x => x.StoryHtml).MaximumLength(RecipeConstraints.HtmlMaxLength).WithMessage("Текст задовгий.");

        RuleFor(x => x.GalleryIds).NotNull().Must(ids => ids.Count <= RecipeConstraints.MaxGalleryImages)
            .WithMessage($"У галереї — не більше {RecipeConstraints.MaxGalleryImages} фото.");
        RuleFor(x => x.TagIds).NotNull().Must(ids => ids.Count <= RecipeConstraints.MaxTags)
            .WithMessage($"Тегів — не більше {RecipeConstraints.MaxTags}.");
        RuleFor(x => x.IngredientGroups).NotNull()
            .Must(g => g.Count <= RecipeConstraints.MaxGroups).WithMessage($"Груп — не більше {RecipeConstraints.MaxGroups}.")
            .Must(g => g.Sum(x => x.Ingredients?.Count ?? 0) <= RecipeConstraints.MaxIngredients)
            .WithMessage($"Інгредієнтів — не більше {RecipeConstraints.MaxIngredients}.");
        RuleFor(x => x.Steps).NotNull().Must(s => s.Count <= RecipeConstraints.MaxSteps)
            .WithMessage($"Кроків — не більше {RecipeConstraints.MaxSteps}.");

        RuleForEach(x => x.IngredientGroups).ChildRules(group =>
        {
            group.RuleFor(g => g.Title).MaximumLength(RecipeConstraints.GroupTitleMaxLength)
                .WithMessage($"Назва групи — не більше {RecipeConstraints.GroupTitleMaxLength} символів.");
            group.RuleFor(g => g.Ingredients).NotNull();
            group.RuleForEach(g => g.Ingredients).ChildRules(item =>
            {
                item.RuleFor(i => i.IngredientId).NotEmpty().WithMessage("Оберіть інгредієнт.");
                item.RuleFor(i => i.Amount).GreaterThan(0).LessThanOrEqualTo(RecipeConstraints.MaxAmount)
                    .When(i => i.Amount.HasValue).WithMessage("Кількість має бути додатною.");
                item.RuleFor(i => i.UnitId).NotNull().When(i => i.Amount.HasValue).WithMessage("Оберіть одиницю.");
                item.RuleFor(i => i.UnitId).Null().When(i => !i.Amount.HasValue)
                    .WithMessage("Вкажіть кількість або залиште «за смаком» без одиниці.");
                item.RuleFor(i => i.Note).MaximumLength(RecipeConstraints.NoteMaxLength)
                    .WithMessage($"Примітка — не більше {RecipeConstraints.NoteMaxLength} символів.");
            });
        });

        RuleForEach(x => x.Steps).ChildRules(step =>
        {
            step.RuleFor(s => s.Text).Cascade(CascadeMode.Stop)
                .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Опишіть крок.")
                .MaximumLength(RecipeConstraints.StepTextMaxLength)
                .WithMessage($"Крок — не більше {RecipeConstraints.StepTextMaxLength} символів.");
            step.RuleFor(s => s.TimerSeconds).InclusiveBetween(1, RecipeConstraints.MaxTimerSeconds)
                .When(s => s.TimerSeconds.HasValue).WithMessage("Таймер — від 1 секунди до 24 годин.");
        });
    }
}
