using System.Linq.Expressions;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Adaptations;
using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Collections;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Common;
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

namespace CulinarySocial.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IApplicationDbContext
{
    // Користувачі
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<EmailToken> EmailTokens => Set<EmailToken>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<Follow> Follows => Set<Follow>();
    public DbSet<ChefProfile> ChefProfiles => Set<ChefProfile>();
    public DbSet<VerificationRequest> VerificationRequests => Set<VerificationRequest>();
    public DbSet<RecipeLike> RecipeLikes => Set<RecipeLike>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<CommentLike> CommentLikes => Set<CommentLike>();
    public DbSet<ReviewPhoto> ReviewPhotos => Set<ReviewPhoto>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<CollectionRecipe> CollectionRecipes => Set<CollectionRecipe>();
    public DbSet<ShoppingListItem> ShoppingListItems => Set<ShoppingListItem>();
    public DbSet<ShoppingListSource> ShoppingListSources => Set<ShoppingListSource>();
    public DbSet<RecipeAdaptation> RecipeAdaptations => Set<RecipeAdaptation>();
    public DbSet<AiRequestLog> AiRequestLogs => Set<AiRequestLog>();
    public DbSet<AiResponseCache> AiResponseCaches => Set<AiResponseCache>();
    public DbSet<AiFeedback> AiFeedbacks => Set<AiFeedback>();

    // Довідники
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<IngredientCategory> IngredientCategories => Set<IngredientCategory>();
    public DbSet<Allergen> Allergens => Set<Allergen>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Cuisine> Cuisines => Set<Cuisine>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();

    // Медіа
    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();

    // Рецепти
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<RecipeDailyStats> RecipeDailyStats => Set<RecipeDailyStats>();

    // Блог
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<BlogPostLike> BlogPostLikes => Set<BlogPostLike>();

    // Сети меню
    public DbSet<MenuSet> MenuSets => Set<MenuSet>();
    public DbSet<MenuSetLike> MenuSetLikes => Set<MenuSetLike>();
    public DbSet<SavedMenuSet> SavedMenuSets => Set<SavedMenuSet>();

    // Сповіщення
    public DbSet<Notification> Notifications => Set<Notification>();

    // Модерація
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ContentAppeal> ContentAppeals => Set<ContentAppeal>();
    public DbSet<UserSanction> UserSanctions => Set<UserSanction>();
    public DbSet<ModerationAction> ModerationActions => Set<ModerationAction>();

    // Налаштування з адмінки
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Розширення PostgreSQL для нечіткого пошуку (автодоповнення, пошук з одруківками)
        modelBuilder.HasPostgresExtension("pg_trgm");

        // Конфігурації сутностей — окремі класи IEntityTypeConfiguration<T> у Configurations/
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        ApplyDomainGeneratedKeys(modelBuilder);
        ApplySoftDeleteFilters(modelBuilder);
    }

    /// <summary>
    /// Id усіх сутностей Entity генерує домен (Guid v7), а не БД. Без ValueGeneratedNever EF вважав би
    /// новий дочірній рядок (крок, інгредієнт) з уже заповненим Id наявним і робив би UPDATE замість INSERT.
    /// </summary>
    private static void ApplyDomainGeneratedKeys(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(Entity).IsAssignableFrom(t.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
        }
    }

    /// <summary>
    /// Для кожної сутності ISoftDeletable додає фільтр «DeletedAt IS NULL». Для відгуків — ще й «не приховано»:
    /// тоді прихований зникає зі списків, рейтингу й популярності одразу, без умови в кожному запиті.
    /// У рецептів, постів і сетів IsHidden — це статус (не колонка), його перевіряють запити видимості.
    /// </summary>
    private static void ApplySoftDeleteFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            if (!typeof(ISoftDeletable).IsAssignableFrom(clrType) || entityType.BaseType is not null)
            {
                continue;
            }

            var parameter = Expression.Parameter(clrType, "e");
            var body = Expression.Equal(
                Expression.Property(parameter, nameof(ISoftDeletable.DeletedAt)),
                Expression.Constant(null, typeof(DateTimeOffset?)));

            if (entityType.FindProperty(nameof(IModerated.IsHidden)) is not null)
            {
                body = Expression.AndAlso(body, Expression.Not(Expression.Property(parameter, nameof(IModerated.IsHidden))));
            }

            modelBuilder.Entity(clrType).HasQueryFilter(Expression.Lambda(body, parameter));
        }
    }
}
