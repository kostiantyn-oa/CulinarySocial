using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Recipes;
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

    DbSet<Ingredient> Ingredients { get; }
    DbSet<IngredientCategory> IngredientCategories { get; }
    DbSet<Allergen> Allergens { get; }
    DbSet<Unit> Units { get; }
    DbSet<Cuisine> Cuisines { get; }
    DbSet<Category> Categories { get; }
    DbSet<Tag> Tags { get; }

    DbSet<MediaFile> MediaFiles { get; }

    DbSet<Recipe> Recipes { get; }
    DbSet<RecipeIngredient> RecipeIngredients { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
