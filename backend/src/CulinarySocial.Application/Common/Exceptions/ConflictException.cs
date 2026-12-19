namespace CulinarySocial.Application.Common.Exceptions;

/// <summary>Порушення унікальності чи стану (email уже зайнятий тощо) → 409.</summary>
public sealed class ConflictException(string message) : Exception(message);
