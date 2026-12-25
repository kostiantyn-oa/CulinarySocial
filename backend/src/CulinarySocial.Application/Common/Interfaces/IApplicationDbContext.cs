using CulinarySocial.Domain.Adaptations;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Collections;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Notifications;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Settings;
using CulinarySocial.Domain.Shopping;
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
    DbSet<UserSettings> UserSettings { get; }
    DbSet<Follow> Follows { get; }
    DbSet<ChefProfile> ChefProfiles { get; }
    DbSet<VerificationRequest> VerificationRequests { get; }
    DbSet<RecipeLike> RecipeLikes { get; }
    DbSet<Review> Reviews { get; }
    DbSet<Comment> Comments { get; }
    DbSet<CommentLike> CommentLikes { get; }
    DbSet<ReviewPhoto> ReviewPhotos { get; }
    DbSet<Collection> Collections { get; }
    DbSet<CollectionRecipe> CollectionRecipes { get; }
    DbSet<ShoppingListItem> ShoppingListItems { get; }
    DbSet<ShoppingListSource> ShoppingListSources { get; }

    DbSet<RecipeAdaptation> RecipeAdaptations { get; }
    DbSet<AiRequestLog> AiRequestLogs { get; }
    DbSet<AiResponseCache> AiResponseCaches { get; }
    DbSet<AiFeedback> AiFeedbacks { get; }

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
    DbSet<RecipeDailyStats> RecipeDailyStats { get; }

    DbSet<BlogPost> BlogPosts { get; }
    DbSet<BlogPostLike> BlogPostLikes { get; }

    DbSet<MenuSet> MenuSets { get; }
    DbSet<MenuSetLike> MenuSetLikes { get; }
    DbSet<SavedMenuSet> SavedMenuSets { get; }

    DbSet<Notification> Notifications { get; }

    DbSet<Report> Reports { get; }
    DbSet<ContentAppeal> ContentAppeals { get; }
    DbSet<UserSanction> UserSanctions { get; }
    DbSet<ModerationAction> ModerationActions { get; }

    DbSet<SystemSetting> SystemSettings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
