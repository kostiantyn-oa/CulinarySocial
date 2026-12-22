using CulinarySocial.Domain.Assistant;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class AiRequestLogConfiguration : IEntityTypeConfiguration<AiRequestLog>
{
    public void Configure(EntityTypeBuilder<AiRequestLog> builder)
    {
        builder.ToTable("AiRequestLogs");
        builder.Property(l => l.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Model).HasMaxLength(AiRequestLog.ModelMaxLength).IsRequired();
        builder.HasIndex(l => new { l.UserId, l.CreatedAt }); // денний ліміт користувача
        builder.HasIndex(l => l.CreatedAt); // межа сайту і статистика
        builder.HasOne<User>().WithMany().HasForeignKey(l => l.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AiResponseCacheConfiguration : IEntityTypeConfiguration<AiResponseCache>
{
    public void Configure(EntityTypeBuilder<AiResponseCache> builder)
    {
        builder.ToTable("AiResponseCache");
        builder.HasKey(c => c.KeyHash);
        builder.Property(c => c.KeyHash).HasMaxLength(64);
        builder.Property(c => c.Model).HasMaxLength(AiRequestLog.ModelMaxLength).IsRequired();
        builder.Property(c => c.ResponseJson).HasColumnType("jsonb").IsRequired();
        builder.HasIndex(c => c.ExpiresAt);
    }
}

internal sealed class AiFeedbackConfiguration : IEntityTypeConfiguration<AiFeedback>
{
    public void Configure(EntityTypeBuilder<AiFeedback> builder)
    {
        builder.ToTable("AiFeedback");
        builder.HasKey(f => new { f.AiRequestLogId, f.UserId });
        builder.HasOne<AiRequestLog>().WithMany().HasForeignKey(f => f.AiRequestLogId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
