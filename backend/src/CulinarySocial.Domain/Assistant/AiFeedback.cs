namespace CulinarySocial.Domain.Assistant;

/// <summary>Оцінка відповіді «корисно / некорисно». Ключ — (AiRequestLogId, UserId): одна оцінка, її можна змінити.</summary>
public sealed class AiFeedback
{
    private AiFeedback() { } // для EF Core

    public AiFeedback(Guid aiRequestLogId, Guid userId, bool isPositive)
    {
        AiRequestLogId = aiRequestLogId;
        UserId = userId;
        IsPositive = isPositive;
    }

    public Guid AiRequestLogId { get; private set; }
    public Guid UserId { get; private set; }
    public bool IsPositive { get; private set; }

    public void Change(bool isPositive) => IsPositive = isPositive;
}
