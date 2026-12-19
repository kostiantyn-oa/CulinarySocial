namespace CulinarySocial.Application.Common.Exceptions;

/// <summary>Немає прав на дію (наприклад, редагування чужого рецепта) → 403.</summary>
public sealed class ForbiddenAccessException(string message = "Недостатньо прав для цієї дії.")
    : Exception(message);
