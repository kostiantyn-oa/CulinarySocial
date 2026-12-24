using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class ChefProfileConfiguration : IEntityTypeConfiguration<ChefProfile>
{
    public void Configure(EntityTypeBuilder<ChefProfile> builder)
    {
        builder.ToTable("ChefProfiles");
        builder.HasKey(p => p.UserId);
        builder.Property(p => p.UserId).ValueGeneratedNever();
        builder.Property(p => p.Specializations).HasColumnType("text[]");
        builder.Property(p => p.Experience).HasMaxLength(ChefConstraints.ExperienceMaxLength);
        builder.Property(p => p.Workplace).HasMaxLength(ChefConstraints.WorkplaceMaxLength);
        builder.HasOne<User>().WithOne().HasForeignKey<ChefProfile>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class VerificationRequestConfiguration : IEntityTypeConfiguration<VerificationRequest>
{
    public void Configure(EntityTypeBuilder<VerificationRequest> builder)
    {
        builder.ToTable("VerificationRequests");
        builder.Property(r => r.Text).HasMaxLength(VerificationConstraints.TextMaxLength).IsRequired();
        builder.Property(r => r.Links).HasColumnType("text[]");
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.ModeratorComment).HasMaxLength(VerificationConstraints.CommentMaxLength);
        builder.Ignore(r => r.RetryAt);

        builder.HasIndex(r => new { r.Status, r.CreatedAt }); // черга модератора
        builder.HasIndex(r => new { r.UserId, r.CreatedAt });
        // Одна заявка на розгляді, навіть якщо форму надіслано двічі одночасно
        builder.HasIndex(r => r.UserId, "IX_VerificationRequests_UserId_Pending").IsUnique().HasFilter("\"Status\" = 'Pending'");

        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.ModeratorId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(r => r.Photos).WithOne().HasForeignKey(p => p.RequestId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Photos).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class VerificationPhotoConfiguration : IEntityTypeConfiguration<VerificationPhoto>
{
    public void Configure(EntityTypeBuilder<VerificationPhoto> builder)
    {
        builder.ToTable("VerificationPhotos");
        builder.HasKey(p => new { p.RequestId, p.MediaId });
        builder.HasOne<MediaFile>().WithMany().HasForeignKey(p => p.MediaId).OnDelete(DeleteBehavior.Cascade);
    }
}
