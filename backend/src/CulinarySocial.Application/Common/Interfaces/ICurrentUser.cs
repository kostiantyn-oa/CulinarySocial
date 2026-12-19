using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>Поточний користувач запиту (з JWT). Реалізація — в Api через HttpContext.</summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(Role role);
}
