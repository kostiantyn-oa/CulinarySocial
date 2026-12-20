namespace CulinarySocial.Domain.Recipes;

/// <summary>Основні поля рецепта з редактора.</summary>
public sealed record RecipeDetails(
    string Title,
    string? Description,
    Guid? CoverId,
    Guid? CuisineId,
    Guid? CategoryId,
    Difficulty Difficulty,
    int? PrepMinutes,
    int? CookMinutes,
    int Servings,
    string? VideoUrl);

/// <param name="Id">null — новий рядок; інакше — наявний (id зберігаються між збереженнями: на них посилаються адаптації)</param>
/// <param name="Amount">null — «за смаком»</param>
public sealed record RecipeIngredientInput(
    Guid? Id,
    Guid IngredientId,
    decimal? Amount,
    Guid? UnitId,
    string? Note,
    bool IsOptional,
    bool IsMain);

public sealed record IngredientGroupInput(Guid? Id, string? Title, IReadOnlyList<RecipeIngredientInput> Ingredients);

public sealed record StepInput(Guid? Id, string Text, Guid? ImageId, int? TimerSeconds);
