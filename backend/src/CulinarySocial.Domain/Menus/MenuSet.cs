using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Menus;

public static class MenuConstraints
{
    public const int TitleMaxLength = 150;
    public const int SlugMaxLength = 170; // назва + суфікс «-2»
    public const int DescriptionMaxLength = 2000;
    public const int SectionTitleMaxLength = 100;
    public const int MaxSections = 14; // меню на два тижні
    public const int MaxItems = 60;
    public const int MaxTags = 5;
    public const int MinGuests = 1;
    public const int MaxGuests = 100;
}

public enum MenuLayout
{
    /// <summary>«Закуска», «Основна страва», «Десерт», «Напій»</summary>
    Sections,
    /// <summary>«Меню на тиждень»</summary>
    Days,
}

/// <param name="Title">null — без назви: у розкладці за днями сайт покаже «День 1»</param>
public sealed record MenuSectionInput(string? Title, IReadOnlyList<Guid> RecipeIds);

/// <summary>Авторський сет меню кухаря: впорядковані рецепти за секціями або днями.</summary>
public sealed class MenuSet : AuditableEntity, ISoftDeletable, IModerated
{
    private readonly List<MenuSetSection> _sections = [];
    private readonly List<MenuSetTag> _tags = [];

    private MenuSet() { } // для EF Core

    private MenuSet(Guid authorId, string title, string slug)
    {
        AuthorId = authorId;
        Title = NormalizeTitle(title);
        Slug = slug;
    }

    public Guid AuthorId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public string? Description { get; private set; }
    /// <summary>null — на картці фото першого рецепта</summary>
    public Guid? CoverId { get; private set; }
    public MenuLayout Layout { get; private set; }
    public ContentStatus Status { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    /// <summary>Денормалізовані лічильники</summary>
    public int LikesCount { get; private set; }
    public int SavesCount { get; private set; }
    /// <summary>Зростає з кожним збереженням: інакше зміна лише секцій не оновила б UpdatedAt сету</summary>
    public int Revision { get; private set; }

    public IReadOnlyCollection<MenuSetSection> Sections => _sections.AsReadOnly();
    public IReadOnlyCollection<MenuSetTag> Tags => _tags.AsReadOnly();
    public bool WasEverPublished => PublishedAt is not null;

    /// <summary>Рецепти в порядку показу; страва, що є у двох днях, — двічі.</summary>
    public IEnumerable<Guid> RecipeIds => _sections.OrderBy(s => s.Order).SelectMany(s => s.Items.OrderBy(i => i.Order)).Select(i => i.RecipeId);

    public static MenuSet CreateDraft(Guid authorId, string title, string slug) => new(authorId, title, slug);

    public bool IsOwnedBy(Guid userId) => AuthorId == userId;

    public void Update(
        string title, string? description, Guid? coverId, MenuLayout layout,
        IReadOnlyList<MenuSectionInput> sections, IReadOnlyCollection<Guid> tagIds)
    {
        var text = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (text?.Length > MenuConstraints.DescriptionMaxLength)
        {
            throw new DomainException($"Опис — не більше {MenuConstraints.DescriptionMaxLength} символів.");
        }
        var tags = tagIds.Distinct().ToList();
        if (tags.Count > MenuConstraints.MaxTags)
        {
            throw new DomainException($"Тегів — не більше {MenuConstraints.MaxTags}.");
        }

        Title = NormalizeTitle(title);
        Description = text;
        CoverId = coverId;
        Layout = layout;
        SetSections(sections);
        Revision++;

        _tags.RemoveAll(t => !tags.Contains(t.TagId));
        _tags.AddRange(tags.Where(id => _tags.TrueForAll(t => t.TagId != id)).Select(id => new MenuSetTag(Id, id)).ToList());

        if (Status == ContentStatus.Published && GetPublishProblems() is { Count: > 0 } problems)
        {
            throw new DomainException(string.Join(" ", problems));
        }
    }

    /// <summary>Адреса йде за назвою лише до першої публікації: потім на неї вже є посилання.</summary>
    public void ChangeSlug(string slug)
    {
        if (WasEverPublished)
        {
            throw new DomainException("Адресу опублікованого сету змінити не можна.");
        }
        Slug = slug;
    }

    /// <summary>Що заважає публікації (порожньо — можна). Роль і email перевіряє Application.</summary>
    public IReadOnlyList<string> GetPublishProblems()
    {
        var days = Layout == MenuLayout.Days;
        if (_sections.Count == 0)
        {
            return [days ? "Додайте хоча б один день із рецептами." : "Додайте хоча б одну секцію з рецептами."];
        }

        var problems = new List<string>();
        if (_sections.Exists(s => s.Items.Count == 0))
        {
            problems.Add(days ? "У кожному дні має бути хоча б один рецепт." : "У кожній секції має бути хоча б один рецепт.");
        }
        if (!days && _sections.Exists(s => s.Title is null))
        {
            problems.Add("Назвіть кожну секцію.");
        }
        return problems;
    }

    public void Publish(DateTimeOffset now)
    {
        if (Status == ContentStatus.Hidden)
        {
            throw new DomainException("Сет меню приховано модератором.");
        }
        if (GetPublishProblems() is { Count: > 0 } problems)
        {
            throw new DomainException(string.Join(" ", problems));
        }

        Status = ContentStatus.Published;
        PublishedAt ??= now;
    }

    public bool IsHidden => Status == ContentStatus.Hidden;

    public void Hide() => Status = ContentStatus.Hidden;

    /// <summary>Модерація повертає запис. Якщо автор за цей час прибрав обов'язкове — він стає чернеткою.</summary>
    public void Unhide()
    {
        if (IsHidden)
        {
            Status = WasEverPublished && GetPublishProblems().Count == 0 ? ContentStatus.Published : ContentStatus.Draft;
        }
    }

    /// <summary>
    /// Рядки перевикористовуються за позицією: автозбереження кожні 30 с не видаляє й не створює
    /// все заново, у БД ідуть лише справжні зміни.
    /// </summary>
    private void SetSections(IReadOnlyList<MenuSectionInput> inputs)
    {
        if (inputs.Count > MenuConstraints.MaxSections)
        {
            throw new DomainException($"Секцій (днів) — не більше {MenuConstraints.MaxSections}.");
        }
        if (inputs.Sum(s => s.RecipeIds.Count) > MenuConstraints.MaxItems)
        {
            throw new DomainException($"У сеті — не більше {MenuConstraints.MaxItems} рецептів.");
        }

        var ordered = _sections.OrderBy(s => s.Order).ToList();
        for (var i = 0; i < inputs.Count; i++)
        {
            var section = i < ordered.Count ? ordered[i] : new MenuSetSection(Id, i);
            section.Update(inputs[i]);
            if (i >= ordered.Count)
            {
                _sections.Add(section);
            }
        }
        foreach (var extra in ordered.Skip(inputs.Count))
        {
            _sections.Remove(extra);
        }
    }

    private static string NormalizeTitle(string title)
    {
        var normalized = string.Join(' ', title.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return normalized.Length is 0 or > MenuConstraints.TitleMaxLength
            ? throw new DomainException($"Назва сету — від 1 до {MenuConstraints.TitleMaxLength} символів.")
            : normalized;
    }
}

/// <summary>Секція або день сету.</summary>
public sealed class MenuSetSection : Entity
{
    private readonly List<MenuSetItem> _items = [];

    private MenuSetSection() { } // для EF Core

    internal MenuSetSection(Guid menuSetId, int order)
    {
        MenuSetId = menuSetId;
        Order = order;
    }

    public Guid MenuSetId { get; private set; }
    public string? Title { get; private set; }
    public int Order { get; private set; }
    public IReadOnlyCollection<MenuSetItem> Items => _items.AsReadOnly();

    internal void Update(MenuSectionInput input)
    {
        var title = string.IsNullOrWhiteSpace(input.Title) ? null : input.Title.Trim();
        if (title?.Length > MenuConstraints.SectionTitleMaxLength)
        {
            throw new DomainException($"Назва секції — не більше {MenuConstraints.SectionTitleMaxLength} символів.");
        }
        if (input.RecipeIds.Distinct().Count() != input.RecipeIds.Count)
        {
            throw new DomainException("Рецепт уже є в цій секції.");
        }

        Title = title;
        var ordered = _items.OrderBy(i => i.Order).ToList();
        for (var i = 0; i < input.RecipeIds.Count; i++)
        {
            if (i < ordered.Count)
            {
                ordered[i].SetRecipe(input.RecipeIds[i]);
            }
            else
            {
                _items.Add(new MenuSetItem(Id, input.RecipeIds[i], i));
            }
        }
        foreach (var extra in ordered.Skip(input.RecipeIds.Count))
        {
            _items.Remove(extra);
        }
    }
}

public sealed class MenuSetItem : Entity
{
    private MenuSetItem() { } // для EF Core

    internal MenuSetItem(Guid sectionId, Guid recipeId, int order)
    {
        SectionId = sectionId;
        RecipeId = recipeId;
        Order = order;
    }

    public Guid SectionId { get; private set; }
    public Guid RecipeId { get; private set; }
    public int Order { get; private set; }

    internal void SetRecipe(Guid recipeId) => RecipeId = recipeId;
}

public sealed class MenuSetTag
{
    private MenuSetTag() { } // для EF Core

    internal MenuSetTag(Guid menuSetId, Guid tagId)
    {
        MenuSetId = menuSetId;
        TagId = tagId;
    }

    public Guid MenuSetId { get; private set; }
    public Guid TagId { get; private set; }
}

/// <summary>Лайк сету. Ключ — (UserId, MenuSetId).</summary>
public sealed class MenuSetLike
{
    private MenuSetLike() { } // для EF Core

    public MenuSetLike(Guid userId, Guid menuSetId, DateTimeOffset createdAt)
    {
        UserId = userId;
        MenuSetId = menuSetId;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; private set; }
    public Guid MenuSetId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}

/// <summary>Збережений сет — у «Моїх колекціях». Ключ — (UserId, MenuSetId).</summary>
public sealed class SavedMenuSet
{
    private SavedMenuSet() { } // для EF Core

    public SavedMenuSet(Guid userId, Guid menuSetId, DateTimeOffset savedAt)
    {
        UserId = userId;
        MenuSetId = menuSetId;
        SavedAt = savedAt;
    }

    public Guid UserId { get; private set; }
    public Guid MenuSetId { get; private set; }
    public DateTimeOffset SavedAt { get; private set; }
}
