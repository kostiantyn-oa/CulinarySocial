namespace CulinarySocial.Domain.Collections;

public static class CollectionConstraints
{
    public const string DefaultName = "Збережене";
    public const int NameMaxLength = 80;
    public const int DescriptionMaxLength = 500;
    /// <summary>Технічна межа: список колекцій віддається без пагінації</summary>
    public const int MaxPerUser = 100;
}
