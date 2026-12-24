namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Запис щоденної статистики рецептів. Окремо від DbContext, бо потрібен «INSERT … ON CONFLICT DO UPDATE»
/// PostgreSQL: два одночасні перегляди не створять двох рядків і не загублять один одного.
/// </summary>
public interface IRecipeStatsStore
{
    Task AddViewAsync(Guid recipeId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>Перераховує лайки й збереження за день [from; to) від фактичних рядків; перегляди не чіпає.</summary>
    Task RefreshDayAsync(IReadOnlyCollection<Guid> recipeIds, DateOnly date, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    /// <summary>Перше заповнення: якщо таблиця порожня, відновлює лайки й збереження минулих днів.</summary>
    Task BackfillAsync(CancellationToken cancellationToken);
}
