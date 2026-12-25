namespace CulinarySocial.Domain.Common;

/// <summary>Контент, який модерація може приховати й повернути. Приховане бачать лише автор і модератори.</summary>
public interface IModerated
{
    bool IsHidden { get; }
    void Hide();
    void Unhide();
}
