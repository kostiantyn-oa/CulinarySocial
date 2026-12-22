using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class UserSocialLinkConfiguration : IEntityTypeConfiguration<UserSocialLink>
{
    public void Configure(EntityTypeBuilder<UserSocialLink> builder)
    {
        builder.ToTable("UserSocialLinks");
        builder.HasKey(l => new { l.UserId, l.Type }); // одне посилання кожного типу
        builder.Property(l => l.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Url).HasMaxLength(UserConstraints.SocialLinkUrlMaxLength).IsRequired();
    }
}

internal sealed class UserAllergenConfiguration : IEntityTypeConfiguration<UserAllergen>
{
    public void Configure(EntityTypeBuilder<UserAllergen> builder)
    {
        builder.ToTable("UserAllergens");
        builder.HasKey(a => new { a.UserId, a.AllergenId });
        builder.HasOne<Allergen>().WithMany().HasForeignKey(a => a.AllergenId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UserDietConfiguration : IEntityTypeConfiguration<UserDiet>
{
    public void Configure(EntityTypeBuilder<UserDiet> builder)
    {
        builder.ToTable("UserDiets");
        builder.HasKey(d => new { d.UserId, d.Diet });
        builder.Property(d => d.Diet).HasConversion<string>().HasMaxLength(20);
    }
}

internal sealed class UserDislikedIngredientConfiguration : IEntityTypeConfiguration<UserDislikedIngredient>
{
    public void Configure(EntityTypeBuilder<UserDislikedIngredient> builder)
    {
        builder.ToTable("UserDislikedIngredients");
        builder.HasKey(i => new { i.UserId, i.IngredientId });
        builder.HasOne<Ingredient>().WithMany().HasForeignKey(i => i.IngredientId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("UserSettings");
        builder.HasKey(s => s.UserId);
        builder.Property(s => s.ThemeMode).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.AccentColor).HasConversion<string>().HasMaxLength(20);
        builder.HasOne<User>().WithOne().HasForeignKey<UserSettings>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class FollowConfiguration : IEntityTypeConfiguration<Follow>
{
    public void Configure(EntityTypeBuilder<Follow> builder)
    {
        builder.ToTable("Follows", t => t.HasCheckConstraint("CK_Follows_NotSelf", "\"FollowerId\" <> \"FolloweeId\""));
        builder.HasKey(f => new { f.FollowerId, f.FolloweeId }); // «на кого я підписаний» — префікс ключа
        builder.HasIndex(f => new { f.FolloweeId, f.CreatedAt }); // «мої підписники», новіші першими
        builder.HasOne<User>().WithMany().HasForeignKey(f => f.FollowerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(f => f.FolloweeId).OnDelete(DeleteBehavior.Cascade);
    }
}
