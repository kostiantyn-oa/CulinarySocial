namespace CulinarySocial.Domain.Common;

/// <summary>Час створення та зміни (UTC). Проставляє EF Core interceptor, а не код сутності.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; }
    DateTimeOffset UpdatedAt { get; }
}
