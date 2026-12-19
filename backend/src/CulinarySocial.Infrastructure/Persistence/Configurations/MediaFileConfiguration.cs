using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class MediaFileConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.ToTable("MediaFiles");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Path).HasMaxLength(MediaFile.PathMaxLength).IsRequired();
        builder.HasIndex(m => m.Path).IsUnique();
        builder.Property(m => m.ContentType).HasMaxLength(MediaFile.ContentTypeMaxLength).IsRequired();
        builder.HasIndex(m => m.OwnerId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(m => m.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
