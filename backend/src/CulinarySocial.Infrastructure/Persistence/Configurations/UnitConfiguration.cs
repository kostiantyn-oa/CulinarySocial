using CulinarySocial.Domain.Dictionaries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.ToTable("Units");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedNever();
        builder.Property(u => u.Name).HasMaxLength(DictionaryConstraints.NameMaxLength).IsRequired();
        builder.HasIndex(u => u.Name).IsUnique();
        builder.Property(u => u.Abbreviation).HasMaxLength(DictionaryConstraints.UnitAbbreviationMaxLength).IsRequired();
        builder.Property(u => u.Group).HasConversion<string>().HasMaxLength(20);
        builder.Property(u => u.FactorToBase).HasPrecision(12, 6);
    }
}
