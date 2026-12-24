namespace CulinarySocial.Domain.Common;

/// <summary>Статус блог-поста й сету меню — «як у рецептів» (специфікація).</summary>
public enum ContentStatus
{
    Draft,
    Published,
    /// <summary>Приховано модератором</summary>
    Hidden,
}
