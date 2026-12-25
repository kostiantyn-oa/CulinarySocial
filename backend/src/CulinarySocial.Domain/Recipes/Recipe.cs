using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Recipes;

/// <summary>
/// Рецепт — ядро сайту й агрегат: групи інгредієнтів, кроки, галерея й теги змінюються лише через нього.
/// Так правила (ліміти, «кількість ⇒ одиниця», умови публікації, версія) неможливо обійти.
/// </summary>
public sealed class Recipe : AuditableEntity, ISoftDeletable, IModerated
{
    private readonly List<RecipeIngredientGroup> _groups = [];
    private readonly List<RecipeStep> _steps = [];
    private readonly List<RecipeImage> _images = [];
    private readonly List<RecipeTag> _tags = [];

    private Recipe() { } // для EF Core

    private Recipe(Guid authorId, string title, string slug)
    {
        AuthorId = authorId;
        Title = NormalizeTitle(title);
        Slug = slug;
        Status = RecipeStatus.Draft;
        Version = 1;
        Servings = 2;
        Difficulty = Difficulty.Easy;
    }

    public Guid AuthorId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public string? Description { get; private set; }
    public Guid? CoverId { get; private set; }
    public Guid? CuisineId { get; private set; }
    public Guid? CategoryId { get; private set; }
    public Difficulty Difficulty { get; private set; }
    public int? PrepMinutes { get; private set; }
    public int? CookMinutes { get; private set; }
    /// <summary>Базова кількість порцій — від неї рахується масштабування.</summary>
    public int Servings { get; private set; }
    public string? VideoUrl { get; private set; }
    /// <summary>Авторські фішки та поради (HTML з TinyMCE, очищений на бекенді).</summary>
    public string? TipsHtml { get; private set; }
    /// <summary>Історія рецепта (HTML з TinyMCE, очищений на бекенді).</summary>
    public string? StoryHtml { get; private set; }
    /// <summary>Фірмовий рецепт кухаря (до 5) — бейдж, місце вгорі профілю й добірка на головній.</summary>
    public bool IsSignature { get; private set; }
    public RecipeStatus Status { get; private set; }
    /// <summary>Зростає з кожним збереженням ОПУБЛІКОВАНОГО рецепта (правки чернетки її не змінюють).</summary>
    public int Version { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    // Денормалізовані мітки — рахуються з довідника при кожному збереженні
    public bool IsVegan { get; private set; }
    public bool IsVegetarian { get; private set; }
    public bool IsGlutenFree { get; private set; }
    public bool IsLactoseFree { get; private set; }
    public List<string> AllergenSlugs { get; private set; } = [];

    // Денормалізовані лічильники (оновлюються діями на етапі 5)
    public decimal RatingAverage { get; private set; }
    public int RatingCount { get; private set; }
    public int LikesCount { get; private set; }
    public int SavesCount { get; private set; }

    public IReadOnlyCollection<RecipeIngredientGroup> IngredientGroups => _groups.AsReadOnly();
    public IReadOnlyCollection<RecipeStep> Steps => _steps.AsReadOnly();
    public IReadOnlyCollection<RecipeImage> Images => _images.AsReadOnly();
    public IReadOnlyCollection<RecipeTag> Tags => _tags.AsReadOnly();

    public IEnumerable<RecipeIngredient> AllIngredients => _groups.SelectMany(g => g.Items);
    public int? TotalMinutes => PrepMinutes is null && CookMinutes is null ? null : (PrepMinutes ?? 0) + (CookMinutes ?? 0);
    public bool WasEverPublished => PublishedAt is not null;

    public static Recipe CreateDraft(Guid authorId, string title, string slug) => new(authorId, title, slug);

    public static string NormalizeTitle(string title)
    {
        var normalized = string.Join(' ', (title ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (normalized.Length == 0)
        {
            throw new DomainException("Вкажіть назву рецепта.");
        }
        if (normalized.Length > RecipeConstraints.TitleMaxLength)
        {
            throw new DomainException($"Назва — не більше {RecipeConstraints.TitleMaxLength} символів.");
        }
        return normalized;
    }

    public bool IsOwnedBy(Guid userId) => AuthorId == userId;

    public void UpdateDetails(RecipeDetails details)
    {
        Title = NormalizeTitle(details.Title);

        var description = string.IsNullOrWhiteSpace(details.Description) ? null : details.Description.Trim();
        if (description?.Length > RecipeConstraints.DescriptionMaxLength)
        {
            throw new DomainException($"Опис — не більше {RecipeConstraints.DescriptionMaxLength} символів.");
        }
        if (details.Servings is < RecipeConstraints.MinServings or > RecipeConstraints.MaxServings)
        {
            throw new DomainException($"Порцій — від {RecipeConstraints.MinServings} до {RecipeConstraints.MaxServings}.");
        }
        EnsureMinutes(details.PrepMinutes, "Час підготовки");
        EnsureMinutes(details.CookMinutes, "Час приготування");

        Description = description;
        CoverId = details.CoverId;
        CuisineId = details.CuisineId;
        CategoryId = details.CategoryId;
        Difficulty = details.Difficulty;
        PrepMinutes = details.PrepMinutes;
        CookMinutes = details.CookMinutes;
        Servings = details.Servings;
        VideoUrl = string.IsNullOrWhiteSpace(details.VideoUrl) ? null : details.VideoUrl.Trim();
    }

    /// <summary>HTML має бути вже очищений (HtmlSanitizer в Infrastructure).</summary>
    public void UpdateTexts(string? tipsHtml, string? storyHtml)
    {
        TipsHtml = NormalizeHtml(tipsHtml);
        StoryHtml = NormalizeHtml(storyHtml);
    }

    /// <summary>
    /// Синхронізація груп і інгредієнтів за id: наявні оновлюються (і можуть переходити між групами),
    /// нові додаються, відсутні — видаляються. Стабільні id потрібні «Моїм версіям» (заміна конкретного рядка).
    /// </summary>
    public void SetIngredientGroups(IReadOnlyList<IngredientGroupInput> groups)
    {
        if (groups.Count > RecipeConstraints.MaxGroups)
        {
            throw new DomainException($"Груп інгредієнтів — не більше {RecipeConstraints.MaxGroups}.");
        }
        if (groups.Sum(g => g.Ingredients.Count) > RecipeConstraints.MaxIngredients)
        {
            throw new DomainException($"Інгредієнтів — не більше {RecipeConstraints.MaxIngredients}.");
        }

        var existingGroups = _groups.ToDictionary(g => g.Id);
        var existingItems = _groups.SelectMany(g => g.Items).ToDictionary(i => i.Id);
        var keptGroups = new List<RecipeIngredientGroup>();

        for (var g = 0; g < groups.Count; g++)
        {
            var input = groups[g];
            RecipeIngredientGroup group;
            if (input.Id is { } groupId && existingGroups.TryGetValue(groupId, out var found))
            {
                group = found;
                group.Update(input.Title, g);
            }
            else
            {
                group = new RecipeIngredientGroup(Id, input.Title, g);
            }

            var items = new List<RecipeIngredient>();
            for (var i = 0; i < input.Ingredients.Count; i++)
            {
                var itemInput = input.Ingredients[i];
                if (itemInput.Id is { } itemId && existingItems.Remove(itemId, out var item))
                {
                    item.MoveTo(group.Id);
                    item.Update(itemInput, i);
                }
                else
                {
                    item = new RecipeIngredient(group.Id, itemInput, i);
                }
                items.Add(item);
            }

            group.Items.Clear();
            group.Items.AddRange(items);
            keptGroups.Add(group);
        }

        _groups.Clear();
        _groups.AddRange(keptGroups);
    }

    public void SetSteps(IReadOnlyList<StepInput> steps)
    {
        if (steps.Count > RecipeConstraints.MaxSteps)
        {
            throw new DomainException($"Кроків — не більше {RecipeConstraints.MaxSteps}.");
        }

        var existing = _steps.ToDictionary(s => s.Id);
        var result = new List<RecipeStep>();
        for (var i = 0; i < steps.Count; i++)
        {
            if (steps[i].Id is { } stepId && existing.Remove(stepId, out var step))
            {
                step.Update(steps[i], i);
            }
            else
            {
                step = new RecipeStep(Id, steps[i], i);
            }
            result.Add(step);
        }

        _steps.Clear();
        _steps.AddRange(result);
    }

    public void SetGallery(IReadOnlyList<Guid> mediaIds)
    {
        var distinct = mediaIds.Distinct().ToList();
        if (distinct.Count > RecipeConstraints.MaxGalleryImages)
        {
            throw new DomainException($"У галереї — не більше {RecipeConstraints.MaxGalleryImages} фото.");
        }

        var existing = _images.ToDictionary(i => i.MediaId);
        var result = new List<RecipeImage>();
        for (var i = 0; i < distinct.Count; i++)
        {
            if (existing.Remove(distinct[i], out var image))
            {
                image.SetOrder(i);
            }
            else
            {
                image = new RecipeImage(Id, distinct[i], i);
            }
            result.Add(image);
        }

        _images.Clear();
        _images.AddRange(result);
    }

    public void SetTags(IReadOnlyCollection<Guid> tagIds)
    {
        var distinct = tagIds.Distinct().ToList();
        if (distinct.Count > RecipeConstraints.MaxTags)
        {
            throw new DomainException($"Тегів — не більше {RecipeConstraints.MaxTags}.");
        }

        _tags.RemoveAll(t => !distinct.Contains(t.TagId));
        foreach (var tagId in distinct.Where(id => _tags.TrueForAll(t => t.TagId != id)))
        {
            _tags.Add(new RecipeTag(Id, tagId));
        }
    }

    public void ApplyDietLabels(DietLabels labels)
    {
        IsVegan = labels.IsVegan;
        IsVegetarian = labels.IsVegetarian;
        IsGlutenFree = labels.IsGlutenFree;
        IsLactoseFree = labels.IsLactoseFree;
        AllergenSlugs = labels.AllergenSlugs.ToList();
    }

    /// <summary>Slug змінюється лише до першої публікації — інакше зламалися б уже поширені посилання.</summary>
    public void ChangeSlug(string slug)
    {
        if (WasEverPublished)
        {
            throw new DomainException("Адресу опублікованого рецепта змінити не можна.");
        }
        Slug = slug;
    }

    /// <summary>Викликається після кожного збереження змін: опублікований рецепт отримує нову версію.</summary>
    public void MarkEdited()
    {
        if (Status == RecipeStatus.Published)
        {
            Version++;
        }
    }

    /// <summary>Що заважає публікації (порожньо — можна публікувати). Email перевіряє Application.</summary>
    public IReadOnlyList<string> GetPublishProblems()
    {
        var problems = new List<string>();
        if (!AllIngredients.Any())
        {
            problems.Add("Додайте хоча б один інгредієнт.");
        }
        if (_steps.Count == 0)
        {
            problems.Add("Додайте хоча б один крок приготування.");
        }
        return problems;
    }

    public void Publish(DateTimeOffset now)
    {
        if (Status == RecipeStatus.Hidden)
        {
            throw new DomainException("Рецепт приховано модератором.");
        }
        if (Status == RecipeStatus.Published)
        {
            return;
        }

        var problems = GetPublishProblems();
        if (problems.Count > 0)
        {
            throw new DomainException(string.Join(" ", problems));
        }

        Status = RecipeStatus.Published;
        PublishedAt ??= now;
    }

    public bool IsHidden => Status == RecipeStatus.Hidden;

    public void Hide() => Status = RecipeStatus.Hidden;

    /// <summary>Модерація повертає рецепт. Якщо автор за цей час прибрав обов'язкове — він стає чернеткою.</summary>
    public void Unhide()
    {
        if (IsHidden)
        {
            Status = WasEverPublished && GetPublishProblems().Count == 0 ? RecipeStatus.Published : RecipeStatus.Draft;
        }
    }

    /// <summary>Пропозицію інгредієнта об'єднано з наявним: рядки рецепта переходять на нього.</summary>
    public void ReplaceIngredient(Guid fromId, Guid toId)
    {
        foreach (var row in AllIngredients.Where(i => i.IngredientId == fromId))
        {
            row.ReplaceIngredient(toId);
        }
    }

    public void SetSignature(bool isSignature) => IsSignature = isSignature;

    private static void EnsureMinutes(int? minutes, string label)
    {
        if (minutes is { } value && (value < 0 || value > RecipeConstraints.MaxMinutes))
        {
            throw new DomainException($"{label}: від 0 до {RecipeConstraints.MaxMinutes} хвилин.");
        }
    }

    private static string? NormalizeHtml(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }
        if (html.Length > RecipeConstraints.HtmlMaxLength)
        {
            throw new DomainException($"Текст задовгий (максимум {RecipeConstraints.HtmlMaxLength} символів разом із форматуванням).");
        }
        return html.Trim();
    }
}
