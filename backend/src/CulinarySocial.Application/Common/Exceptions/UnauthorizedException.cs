namespace CulinarySocial.Application.Common.Exceptions;

/// <summary>Немає дійсної автентифікації (невірний пароль, відкликаний токен…) → 401.</summary>
public sealed class UnauthorizedException(string message = "Потрібна автентифікація.") : Exception(message);
