using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CulinarySocial.Application.Common.Interfaces;

/// <summary>
/// Доступ до даних для обробників MediatR. Реалізація (AppDbContext + PostgreSQL) — в Infrastructure,
/// тож Application не знає про конкретну БД, а в тестах контекст можна підмінити.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<EmailToken> EmailTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
