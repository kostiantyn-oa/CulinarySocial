using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedNever(); // Guid v7 генерується в домені

        builder.Property(u => u.Email).HasMaxLength(UserConstraints.EmailMaxLength).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.UserName).HasMaxLength(UserConstraints.UserNameMaxLength).IsRequired();
        builder.HasIndex(u => u.UserName).IsUnique();

        builder.Property(u => u.DisplayName).HasMaxLength(UserConstraints.DisplayNameMaxLength).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(UserConstraints.PasswordHashMaxLength);

        builder.Property(u => u.GoogleId).HasMaxLength(UserConstraints.GoogleIdMaxLength);
        builder.HasIndex(u => u.GoogleId).IsUnique(); // у PostgreSQL кілька NULL в unique-індексі дозволені

        builder.Property(u => u.Bio).HasMaxLength(UserConstraints.BioMaxLength);
        builder.Property(u => u.City).HasMaxLength(UserConstraints.CityMaxLength);

        // enum рядком — у pgAdmin видно «Active», а не 0
        builder.Property(u => u.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property(u => u.BlockReason).HasMaxLength(ModerationConstraints.ReasonMaxLength);

        builder.Ignore(u => u.HasPassword);

        // Аватар — посилання на MediaFiles; якщо файл видалено, аватар просто зникає
        builder.HasOne<MediaFile>()
            .WithMany()
            .HasForeignKey(u => u.AvatarId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(u => u.Roles)
            .WithOne()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(u => u.Roles).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(u => u.IsDeactivated);
        // Фонова задача шукає акаунти, яким минуло 30 днів після видалення
        builder.HasIndex(u => u.DeactivatedAt).HasFilter("\"DeactivatedAt\" IS NOT NULL");

        // Профіль і харчовий профіль — дочірні таблиці, що живуть разом із користувачем
        builder.HasMany(u => u.SocialLinks).WithOne().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(u => u.SocialLinks).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(u => u.Allergens).WithOne().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(u => u.Allergens).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(u => u.Diets).WithOne().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(u => u.Diets).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(u => u.DislikedIngredients).WithOne().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(u => u.DislikedIngredients).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
