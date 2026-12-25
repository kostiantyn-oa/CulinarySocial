namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Дострокове скасування access-токенів. JWT перевіряється без БД і живе 15 хвилин; без цього заблокований
/// користувач писав би коментарі ще до чверті години.
/// </summary>
public interface IAccessTokenRevoker
{
    /// <summary>Усі токени користувача, видані до цієї миті, більше не діють.</summary>
    void RevokeAll(Guid userId);

    bool IsRevoked(Guid userId, DateTime issuedAtUtc);

    /// <summary>
    /// З якої миті має діяти новий токен. Зазвичай — зараз, але якщо старі скасовано цієї ж секунди (щойно змінилися ролі),
    /// то на секунду пізніше: час у JWT цілий, і новий токен не відрізнити від скасованого.
    /// </summary>
    DateTime GetValidFrom(Guid userId, DateTime nowUtc);
}
