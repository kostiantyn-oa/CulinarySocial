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
}
