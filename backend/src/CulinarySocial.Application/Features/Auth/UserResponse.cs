using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Features.Auth;

/// <summary>Дані поточного користувача для фронтенду (GET /api/auth/me, відповідь на вхід).</summary>
public sealed record UserResponse(
    Guid Id,
    string Email,
    string UserName,
    string DisplayName,
    Guid? AvatarId,
    string? AvatarUrl,
    bool EmailConfirmed,
    bool HasPassword,
    bool IsGoogleLinked,
    IReadOnlyList<Role> Roles)
{
    public static UserResponse From(User user, string? avatarUrl) => new(
        user.Id,
        user.Email,
        user.UserName,
        user.DisplayName,
        user.AvatarId,
        avatarUrl,
        user.EmailConfirmed,
        user.HasPassword,
        user.GoogleId is not null,
        user.Roles.Select(r => r.Role).Order().ToList());
}
