using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Notifications;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Reviews;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.Property(n => n.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(n => n.Text).HasMaxLength(NotificationConstraints.TextMaxLength);
        builder.Ignore(n => n.IsRead);

        builder.HasIndex(n => new { n.UserId, n.CreatedAt }); // список, новіші першими
        // Лічильник дзвіночка: у частковому індексі лише непрочитані, тож він малий і швидкий
        builder.HasIndex(n => n.UserId, "IX_Notifications_UserId_Unread").HasFilter("\"ReadAt\" IS NULL");

        builder.HasOne<User>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(n => n.ActorId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Recipe>().WithMany().HasForeignKey(n => n.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<BlogPost>().WithMany().HasForeignKey(n => n.BlogPostId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MenuSet>().WithMany().HasForeignKey(n => n.MenuSetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Review>().WithMany().HasForeignKey(n => n.ReviewId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Comment>().WithMany().HasForeignKey(n => n.CommentId).OnDelete(DeleteBehavior.Cascade);
    }
}
