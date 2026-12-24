using CulinarySocial.Domain.Blog;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class BlogPostConfiguration : IEntityTypeConfiguration<BlogPost>
{
    public void Configure(EntityTypeBuilder<BlogPost> builder)
    {
        builder.ToTable("BlogPosts");
        builder.Property(p => p.Title).HasMaxLength(BlogConstraints.TitleMaxLength).IsRequired();
        builder.Property(p => p.Slug).HasMaxLength(BlogConstraints.SlugMaxLength).IsRequired();
        builder.Property(p => p.ContentHtml).HasMaxLength(BlogConstraints.ContentMaxLength);
        builder.Property(p => p.Excerpt).HasMaxLength(BlogConstraints.ExcerptMaxLength);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(p => p.Slug).IsUnique();
        builder.HasIndex(p => new { p.Status, p.PublishedAt }); // стрічка блогу
        builder.HasIndex(p => new { p.AuthorId, p.Status });

        builder.HasOne<User>().WithMany().HasForeignKey(p => p.AuthorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MediaFile>().WithMany().HasForeignKey(p => p.CoverId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(p => p.Tags).WithOne().HasForeignKey(t => t.BlogPostId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.Recipes).WithOne().HasForeignKey(r => r.BlogPostId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(p => p.Recipes).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class BlogPostTagConfiguration : IEntityTypeConfiguration<BlogPostTag>
{
    public void Configure(EntityTypeBuilder<BlogPostTag> builder)
    {
        builder.ToTable("BlogPostTags");
        builder.HasKey(t => new { t.BlogPostId, t.TagId });
        builder.HasIndex(t => t.TagId);
        builder.HasOne<Tag>().WithMany().HasForeignKey(t => t.TagId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BlogPostRecipeConfiguration : IEntityTypeConfiguration<BlogPostRecipe>
{
    public void Configure(EntityTypeBuilder<BlogPostRecipe> builder)
    {
        builder.ToTable("BlogPostRecipes");
        builder.HasKey(r => new { r.BlogPostId, r.RecipeId });
        builder.HasIndex(r => r.RecipeId);
        builder.HasOne<Recipe>().WithMany().HasForeignKey(r => r.RecipeId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BlogPostLikeConfiguration : IEntityTypeConfiguration<BlogPostLike>
{
    public void Configure(EntityTypeBuilder<BlogPostLike> builder)
    {
        builder.ToTable("BlogPostLikes");
        builder.HasKey(l => new { l.UserId, l.BlogPostId });
        builder.HasIndex(l => new { l.BlogPostId, l.CreatedAt });
        builder.HasOne<User>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<BlogPost>().WithMany().HasForeignKey(l => l.BlogPostId).OnDelete(DeleteBehavior.Cascade);
    }
}
