namespace CulinarySocial.Domain.Common;

/// <summary>
/// Базова сутність з Guid v7: упорядкований за часом (швидкі вставки в B-tree індекс)
/// і не вгадується перебором, на відміну від автоінкременту.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}
