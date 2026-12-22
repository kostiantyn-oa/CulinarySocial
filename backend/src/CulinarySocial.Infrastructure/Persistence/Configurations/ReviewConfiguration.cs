using CulinarySocial.Domain.Adaptations;
using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.ToTable("Reviews", t => t.HasCheckConstraint("CK_Reviews_Rating", "\"Rating\" BETWEEN 1 AND 5"));
        builder.Property(r => r.Text).HasMaxLength(ReviewConstraints.TextMaxLength).IsRequired();
        builder.Property(r => r.AuthorReply).HasMaxLength(ReviewConstraints.ReplyMaxLength);
        builder.Ignore(r => r.HasPhotos);

        // Один відгук від користувача на рецепт; видалений (м'яко) не заважає написати новий
        builder.HasIndex(r => new { r.RecipeId, r.UserId }).IsUnique().HasFilter("\"DeletedAt\" IS NULL");
        builder.HasIndex(r => new { r.RecipeId, r.CreatedAt });
        builder.HasIndex(r => r.UserId);

        // Рецепти й користувачі видаляються м'яко, тож каскад не потрібен
        builder.HasOne<Recipe>().WithMany().HasForeignKey(r => r.RecipeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);

        // Версію видалено — відгук лишається, зникає лише позначка «Адаптовано»
        builder.HasOne<RecipeAdaptation>().WithMany().HasForeignKey(r => r.AdaptationId).OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(r => r.Photos).WithOne().HasForeignKey(p => p.ReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Photos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class ReviewPhotoConfiguration : IEntityTypeConfiguration<ReviewPhoto>
{
    public void Configure(EntityTypeBuilder<ReviewPhoto> builder)
    {
        builder.ToTable("ReviewPhotos");
        builder.HasKey(p => new { p.ReviewId, p.MediaId });
        builder.HasOne<MediaFile>().WithMany().HasForeignKey(p => p.MediaId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RecipeLikeConfiguration : IEntityTypeConfiguration<RecipeLike>
{
    public void Configure(EntityTypeBuilder<RecipeLike> builder)
    {
        builder.ToTable("RecipeLikes");
        builder.HasKey(l => new { l.UserId, l.RecipeId });
        builder.HasIndex(l => new { l.RecipeId, l.CreatedAt }); // лічильник і «популярне за тиждень»
        builder.HasOne<User>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Recipe>().WithMany().HasForeignKey(l => l.RecipeId).OnDelete(DeleteBehavior.Cascade);
    }
}
