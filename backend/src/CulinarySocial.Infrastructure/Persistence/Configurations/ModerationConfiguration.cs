using CulinarySocial.Domain.Moderation;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("Reports");
        builder.Property(r => r.TargetType).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Reason).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Comment).HasMaxLength(ModerationConstraints.CommentMaxLength);

        // Одна людина — одна скарга на об'єкт, навіть якщо кнопку натиснули двічі одночасно
        builder.HasIndex(r => new { r.ReporterId, r.TargetType, r.TargetId }).IsUnique();
        // Черга й підрахунок скарг: у частковому індексі лише нерозглянуті
        builder.HasIndex(r => new { r.TargetType, r.TargetId }, "IX_Reports_Target_Pending").HasFilter("\"Status\" = 'Pending'");

        builder.HasOne<User>().WithMany().HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ContentAppealConfiguration : IEntityTypeConfiguration<ContentAppeal>
{
    public void Configure(EntityTypeBuilder<ContentAppeal> builder)
    {
        builder.ToTable("ContentAppeals");
        builder.Property(a => a.TargetType).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Message).HasMaxLength(ModerationConstraints.CommentMaxLength);

        builder.HasIndex(a => new { a.Status, a.CreatedAt }); // черга модератора
        builder.HasIndex(a => new { a.TargetType, a.TargetId }, "IX_ContentAppeals_Target_Pending").IsUnique().HasFilter("\"Status\" = 'Pending'");

        builder.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UserSanctionConfiguration : IEntityTypeConfiguration<UserSanction>
{
    public void Configure(EntityTypeBuilder<UserSanction> builder)
    {
        builder.ToTable("UserSanctions");
        builder.Property(s => s.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.Reason).HasMaxLength(ModerationConstraints.ReasonMaxLength).IsRequired();
        builder.Ignore(s => s.IsBlock);

        builder.HasIndex(s => new { s.UserId, s.CreatedAt });

        builder.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.ModeratorId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ModerationActionConfiguration : IEntityTypeConfiguration<ModerationAction>
{
    // До причини блокування додається термін («До 12.01.2027 14:30. …»), тож колонка трохи довша
    private const int ReasonColumnLength = ModerationConstraints.CommentMaxLength;

    public void Configure(EntityTypeBuilder<ModerationAction> builder)
    {
        builder.ToTable("ModerationActions");
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(a => a.TargetType).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.Label).HasMaxLength(ModerationConstraints.LabelMaxLength).IsRequired();
        builder.Property(a => a.Reason).HasMaxLength(ReasonColumnLength);

        builder.HasIndex(a => a.CreatedAt);
        builder.HasIndex(a => new { a.TargetType, a.TargetId, a.CreatedAt });

        builder.HasOne<User>().WithMany().HasForeignKey(a => a.ModeratorId).OnDelete(DeleteBehavior.Restrict);
    }
}
