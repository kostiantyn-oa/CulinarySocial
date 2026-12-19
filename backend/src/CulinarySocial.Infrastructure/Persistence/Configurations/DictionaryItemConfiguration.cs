using CulinarySocial.Domain.Dictionaries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

/// <summary>Спільна конфігурація простих довідників: унікальні назва та slug.</summary>
internal abstract class DictionaryItemConfiguration<T>(string tableName) : IEntityTypeConfiguration<T>
    where T : DictionaryItem
{
    public virtual void Configure(EntityTypeBuilder<T> builder)
    {
        builder.ToTable(tableName);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(DictionaryConstraints.NameMaxLength).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(DictionaryConstraints.SlugMaxLength).IsRequired();
        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.Slug).IsUnique();
    }
}

internal sealed class CuisineConfiguration() : DictionaryItemConfiguration<Cuisine>("Cuisines");

internal sealed class CategoryConfiguration() : DictionaryItemConfiguration<Category>("Categories");

internal sealed class TagConfiguration() : DictionaryItemConfiguration<Tag>("Tags");

internal sealed class IngredientCategoryConfiguration() : DictionaryItemConfiguration<IngredientCategory>("IngredientCategories");

internal sealed class AllergenConfiguration() : DictionaryItemConfiguration<Allergen>("Allergens");
