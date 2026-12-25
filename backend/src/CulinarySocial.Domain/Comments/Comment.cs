using CulinarySocial.Domain.Common;

namespace CulinarySocial.Domain.Comments;

/// <summary>
/// Коментар до рецепта, блог-поста або сету меню — рівно одне з трьох (CHECK у БД).
/// Вкладеність в один рівень: відповідь завжди прив'язана до кореневого коментаря.
/// Видалення м'яке (IsDeleted): гілка відповідей лишається, замість тексту — «Коментар видалено».
/// Тому тут немає глобального фільтра ISoftDeletable — видалений корінь потрібен у списку.
/// </summary>
public sealed class Comment : AuditableEntity, IModerated
{
    private Comment() { } // для EF Core

    private Comment(Guid userId, string text)
    {
        UserId = userId;
        Text = Normalize(text);
    }

    public Guid? RecipeId { get; private set; }
    public Guid? BlogPostId { get; private set; }
    public Guid? MenuSetId { get; private set; }
    public Guid UserId { get; private set; }
    /// <summary>null — кореневий коментар</summary>
    public Guid? ParentId { get; private set; }
    public string Text { get; private set; } = null!;
    public bool IsEdited { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    /// <summary>Приховано модерацією: гілка лишається, замість тексту — «Коментар приховано модерацією»</summary>
    public bool IsHidden { get; private set; }

    public static Comment ForRecipe(Guid recipeId, Guid userId, string text)
        => new(userId, text) { RecipeId = recipeId };

    public static Comment ForPost(Guid blogPostId, Guid userId, string text)
        => new(userId, text) { BlogPostId = blogPostId };

    public static Comment ForMenu(Guid menuSetId, Guid userId, string text)
        => new(userId, text) { MenuSetId = menuSetId };

    /// <summary>Відповідь на кореневий коментар; об'єкт обговорення — той самий, що в батька.</summary>
    public Comment Reply(Guid userId, string text)
    {
        if (ParentId is not null)
        {
            throw new DomainException("Відповідати можна лише на кореневий коментар.");
        }
        if (IsDeleted || IsHidden)
        {
            throw new DomainException("Не можна відповісти на видалений коментар.");
        }

        return new Comment(userId, text)
        {
            RecipeId = RecipeId,
            BlogPostId = BlogPostId,
            MenuSetId = MenuSetId,
            ParentId = Id,
        };
    }

    /// <summary>Редагування ставить позначку «змінено»; той самий текст — не зміна.</summary>
    public void Edit(string text)
    {
        if (IsDeleted)
        {
            throw new DomainException("Видалений коментар не можна редагувати.");
        }

        var normalized = Normalize(text);
        if (normalized == Text)
        {
            return;
        }

        Text = normalized;
        IsEdited = true;
    }

    /// <summary>Текст лишається в БД для модерації (розгляд скарг), але API його більше не віддає.</summary>
    public void Delete(DateTimeOffset now)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedAt = now;
    }

    public void Hide() => IsHidden = true;

    public void Unhide() => IsHidden = false;

    private static string Normalize(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.Length == 0 || trimmed.Length > CommentConstraints.TextMaxLength)
        {
            throw new DomainException($"Коментар — від 1 до {CommentConstraints.TextMaxLength} символів.");
        }

        return trimmed;
    }
}
