using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Menus;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class MenuSetConfiguration : IEntityTypeConfiguration<MenuSet>
{
    public void Configure(EntityTypeBuilder<MenuSet> builder)
    {
        builder.ToTable("MenuSets");
        builder.Property(m => m.Title).HasMaxLength(MenuConstraints.TitleMaxLength).IsRequired();
        builder.Property(m => m.Slug).HasMaxLength(MenuConstraints.SlugMaxLength).IsRequired();
        builder.Property(m => m.Description).HasMaxLength(MenuConstraints.DescriptionMaxLength);
        builder.Property(m => m.Layout).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(m => m.RecipeIds); // обчислюється із секцій

        builder.HasIndex(m => m.Slug).IsUnique();
        builder.HasIndex(m => new { m.Status, m.PublishedAt }); // каталог
        builder.HasIndex(m => new { m.AuthorId, m.Status });

        builder.HasOne<User>().WithMany().HasForeignKey(m => m.AuthorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MediaFile>().WithMany().HasForeignKey(m => m.CoverId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(m => m.Sections).WithOne().HasForeignKey(s => s.MenuSetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(m => m.Tags).WithOne().HasForeignKey(t => t.MenuSetId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Sections).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(m => m.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class MenuSetSectionConfiguration : IEntityTypeConfiguration<MenuSetSection>
{
    public void Configure(EntityTypeBuilder<MenuSetSection> builder)
    {
        builder.ToTable("MenuSetSections");
        builder.Property(s => s.Title).HasMaxLength(MenuConstraints.SectionTitleMaxLength);
        builder.HasIndex(s => new { s.MenuSetId, s.Order });
        builder.HasMany(s => s.Items).WithOne().HasForeignKey(i => i.SectionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class MenuSetItemConfiguration : IEntityTypeConfiguration<MenuSetItem>
{
    public void Configure(EntityTypeBuilder<MenuSetItem> builder)
    {
        builder.ToTable("MenuSetItems");
        builder.HasIndex(i => new { i.SectionId, i.Order });
        builder.HasIndex(i => i.RecipeId); // «Входить у сети меню»
        builder.HasOne<Recipe>().WithMany().HasForeignKey(i => i.RecipeId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MenuSetTagConfiguration : IEntityTypeConfiguration<MenuSetTag>
{
    public void Configure(EntityTypeBuilder<MenuSetTag> builder)
    {
        builder.ToTable("MenuSetTags");
        builder.HasKey(t => new { t.MenuSetId, t.TagId });
        builder.HasIndex(t => t.TagId);
        builder.HasOne<Tag>().WithMany().HasForeignKey(t => t.TagId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MenuSetLikeConfiguration : IEntityTypeConfiguration<MenuSetLike>
{
    public void Configure(EntityTypeBuilder<MenuSetLike> builder)
    {
        builder.ToTable("MenuSetLikes");
        builder.HasKey(l => new { l.UserId, l.MenuSetId });
        builder.HasIndex(l => new { l.MenuSetId, l.CreatedAt });
        builder.HasOne<User>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MenuSet>().WithMany().HasForeignKey(l => l.MenuSetId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SavedMenuSetConfiguration : IEntityTypeConfiguration<SavedMenuSet>
{
    public void Configure(EntityTypeBuilder<SavedMenuSet> builder)
    {
        builder.ToTable("SavedMenuSets");
        builder.HasKey(s => new { s.UserId, s.MenuSetId });
        builder.HasIndex(s => new { s.UserId, s.SavedAt });
        builder.HasIndex(s => s.MenuSetId);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MenuSet>().WithMany().HasForeignKey(s => s.MenuSetId).OnDelete(DeleteBehavior.Cascade);
    }
}
