namespace CulinarySocial.Domain.Common;

/// <summary>Порушення бізнес-правила всередині домену (Api перетворює на 400).</summary>
public sealed class DomainException(string message) : Exception(message);
