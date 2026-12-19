using CulinarySocial.Domain.Media;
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
    }
}
