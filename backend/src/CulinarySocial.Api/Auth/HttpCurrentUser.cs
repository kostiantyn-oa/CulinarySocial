using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Application.Common.Security;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Api.Auth;

/// <summary>Читає id і ролі користувача з перевіреного JWT.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirst(AppClaimTypes.UserId)?.Value;
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public bool IsAuthenticated => httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;

    public bool IsInRole(Role role) => httpContextAccessor.HttpContext?.User.IsInRole(role.ToString()) ?? false;
}
