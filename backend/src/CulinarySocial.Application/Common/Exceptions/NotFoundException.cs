namespace CulinarySocial.Application.Common.Exceptions;

/// <summary>Об'єкт не знайдено → 404.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }

    public NotFoundException(string entityName, object key)
        : base($"{entityName} з ідентифікатором «{key}» не знайдено.") { }
}
