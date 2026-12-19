namespace CulinarySocial.Domain.Dictionaries;

public enum IngredientStatus
{
    /// <summary>Запропонував автор рецепта, чекає на модератора.</summary>
    Pending,
    Approved,
    Rejected,
    /// <summary>Об'єднано з наявним інгредієнтом (MergedIntoId).</summary>
    Merged,
}
