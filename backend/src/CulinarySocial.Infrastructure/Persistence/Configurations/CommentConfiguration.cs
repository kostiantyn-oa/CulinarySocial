using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        // Рівно один об'єкт обговорення (специфікація): окремі nullable-ключі + CHECK
        builder.ToTable("Comments", t => t.HasCheckConstraint(
            "CK_Comments_SingleTarget", "num_nonnulls(\"RecipeId\", \"BlogPostId\", \"MenuSetId\") = 1"));
        builder.Property(c => c.Text).HasMaxLength(CommentConstraints.TextMaxLength).IsRequired();

        // Сторінка коренів обговорення й відповіді до них
        builder.HasIndex(c => new { c.RecipeId, c.ParentId, c.CreatedAt });
        builder.HasIndex(c => new { c.BlogPostId, c.ParentId, c.CreatedAt });
        builder.HasIndex(c => new { c.MenuSetId, c.ParentId, c.CreatedAt });
        builder.HasIndex(c => c.ParentId);
        builder.HasIndex(c => c.UserId);

        // Рецепти, пости, сети й користувачі видаляються м'яко — каскад не потрібен
        builder.HasOne<Recipe>().WithMany().HasForeignKey(c => c.RecipeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<BlogPost>().WithMany().HasForeignKey(c => c.BlogPostId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MenuSet>().WithMany().HasForeignKey(c => c.MenuSetId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Comment>().WithMany().HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CommentLikeConfiguration : IEntityTypeConfiguration<CommentLike>
{
    public void Configure(EntityTypeBuilder<CommentLike> builder)
    {
        builder.ToTable("CommentLikes");
        builder.HasKey(l => new { l.UserId, l.CommentId });
        builder.HasIndex(l => l.CommentId);
        builder.HasOne<User>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Comment>().WithMany().HasForeignKey(l => l.CommentId).OnDelete(DeleteBehavior.Cascade);
    }
}
