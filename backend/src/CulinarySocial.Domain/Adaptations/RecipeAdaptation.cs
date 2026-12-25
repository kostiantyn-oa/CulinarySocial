using CulinarySocial.Domain.Common;
using CulinarySocial.Domain.Recipes;

namespace CulinarySocial.Domain.Adaptations;

/// <param name="Amount">Кількість на BaseServings порцій; null — «за смаком»</param>
/// <param name="Comment">Як зміняться смак і текстура (пояснення помічника)</param>
public sealed record ReplacementInput(Guid RecipeIngredientId, Guid IngredientId, decimal? Amount, Guid? UnitId, string? Comment);

/// <summary>
/// «Моя версія рецепта»: приватна, зберігає лише зміни — заміни, порції, нотатки (специфікація).
/// Сам рецепт лишається за автором: сторінка версії щоразу накладає зміни на поточний оригінал.
/// </summary>
public sealed class RecipeAdaptation : AuditableEntity
{
    private readonly List<AdaptationReplacement> _replacements = [];

    private RecipeAdaptation() { } // для EF Core

    private RecipeAdaptation(Guid userId, Guid recipeId, int recipeVersion, int baseServings)
    {
        UserId = userId;
        RecipeId = recipeId;
        BaseRecipeVersion = recipeVersion;
        BaseServings = baseServings;
    }

    public Guid UserId { get; private set; }
    public Guid RecipeId { get; private set; }
    /// <summary>Версія оригіналу, яку бачив користувач: більша поточна → «Оригінальний рецепт змінено»</summary>
    public int BaseRecipeVersion { get; private set; }
    /// <summary>На скільки порцій вказано кількості замін. Автор може змінити порції оригіналу — заміни це не зіпсує</summary>
    public int BaseServings { get; private set; }
    public string Title { get; private set; } = null!;
    public int Servings { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<AdaptationReplacement> Replacements => _replacements.AsReadOnly();

    public static RecipeAdaptation Create(
        Guid userId, Guid recipeId, int recipeVersion, int baseServings,
        string title, int servings, string? notes, IReadOnlyList<ReplacementInput> replacements)
    {
        var adaptation = new RecipeAdaptation(userId, recipeId, recipeVersion, baseServings);
        adaptation.Update(title, servings, notes, replacements);
        return adaptation;
    }

    public void Update(string title, int servings, string? notes, IReadOnlyList<ReplacementInput> replacements)
    {
        var trimmedTitle = title.Trim();
        if (trimmedTitle.Length is 0 or > AdaptationConstraints.TitleMaxLength)
        {
            throw new DomainException($"Назва версії — від 1 до {AdaptationConstraints.TitleMaxLength} символів.");
        }
        if (servings is < RecipeConstraints.MinServings or > RecipeConstraints.MaxServings)
        {
            throw new DomainException($"Порцій — від {RecipeConstraints.MinServings} до {RecipeConstraints.MaxServings}.");
        }

        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (trimmedNotes?.Length > AdaptationConstraints.NotesMaxLength)
        {
            throw new DomainException($"Нотатки — не більше {AdaptationConstraints.NotesMaxLength} символів.");
        }

        SetReplacements(replacements);
        if (_replacements.Count == 0 && servings == BaseServings && trimmedNotes is null)
        {
            throw new DomainException("У версії має бути хоча б одна зміна: заміна, інша кількість порцій або нотатка.");
        }

        Title = trimmedTitle;
        Servings = servings;
        Notes = trimmedNotes;
    }

    /// <summary>Пропозицію інгредієнта об'єднано з наявним.</summary>
    public void ReplaceIngredient(Guid fromId, Guid toId)
        => _replacements.FindAll(r => r.NewIngredientId == fromId).ForEach(r => r.ReplaceIngredient(toId));

    public bool IsOutdated(int currentRecipeVersion) => currentRecipeVersion > BaseRecipeVersion;

    /// <summary>
    /// Користувач переглянув зміни оригіналу: позначка зникає, а разом із нею — заміни для інгредієнтів,
    /// які автор прибрав із рецепта.
    /// </summary>
    public void AcceptOriginal(int currentRecipeVersion)
    {
        BaseRecipeVersion = Math.Max(BaseRecipeVersion, currentRecipeVersion);
        _replacements.RemoveAll(r => r.OriginalRecipeIngredientId is null);
    }

    /// <summary>
    /// Одна заміна на рядок рецепта. Рядки, що лишилися, оновлюються, а не перестворюються;
    /// заміни без оригіналу (автор прибрав інгредієнт) чекають на AcceptOriginal.
    /// </summary>
    private void SetReplacements(IReadOnlyList<ReplacementInput> inputs)
    {
        if (inputs.DistinctBy(i => i.RecipeIngredientId).Count() != inputs.Count)
        {
            throw new DomainException("Для одного інгредієнта може бути лише одна заміна.");
        }

        _replacements.RemoveAll(r => r.OriginalRecipeIngredientId is { } id && inputs.All(i => i.RecipeIngredientId != id));
        foreach (var input in inputs)
        {
            var existing = _replacements.Find(r => r.OriginalRecipeIngredientId == input.RecipeIngredientId);
            if (existing is null)
            {
                _replacements.Add(new AdaptationReplacement(Id, input));
            }
            else
            {
                existing.Update(input);
            }
        }
    }
}

public sealed class AdaptationReplacement : Entity
{
    private AdaptationReplacement() { } // для EF Core

    internal AdaptationReplacement(Guid adaptationId, ReplacementInput input)
    {
        AdaptationId = adaptationId;
        OriginalRecipeIngredientId = input.RecipeIngredientId;
        Update(input);
    }

    public Guid AdaptationId { get; private set; }
    /// <summary>Рядок рецепта; null — автор прибрав цей інгредієнт з оригіналу</summary>
    public Guid? OriginalRecipeIngredientId { get; private set; }
    public Guid NewIngredientId { get; private set; }
    /// <summary>На BaseServings порцій; null — «за смаком»</summary>
    public decimal? Amount { get; private set; }
    public Guid? UnitId { get; private set; }
    public string? Comment { get; private set; }

    internal void ReplaceIngredient(Guid ingredientId) => NewIngredientId = ingredientId;

    internal void Update(ReplacementInput input)
    {
        if (input.Amount is <= 0 or > RecipeConstraints.MaxAmount)
        {
            throw new DomainException("Кількість має бути додатною.");
        }
        if (input.Amount is null != input.UnitId is null)
        {
            throw new DomainException("Вкажіть і кількість, і одиницю виміру — або жодної для «за смаком».");
        }

        var comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim();
        if (comment?.Length > AdaptationConstraints.CommentMaxLength)
        {
            throw new DomainException($"Коментар до заміни — не більше {AdaptationConstraints.CommentMaxLength} символів.");
        }

        NewIngredientId = input.IngredientId;
        Amount = input.Amount;
        UnitId = input.UnitId;
        Comment = comment;
    }
}
