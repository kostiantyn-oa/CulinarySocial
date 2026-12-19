using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        builder.ToTable("Ingredients");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.Name).HasMaxLength(DictionaryConstraints.NameMaxLength).IsRequired();
        builder.HasIndex(i => i.Name).IsUnique();
        // GIN-індекс триграм (pg_trgm): швидкий пошук підрядка ILIKE '%бор%' для автодоповнення
        builder.HasIndex(i => i.Name, "IX_Ingredients_Name_Trgm")
            .HasMethod("gin")
            .HasOperators("gin_trgm_ops");

        builder.Property(i => i.Synonyms).HasColumnType("text[]"); // масив PostgreSQL
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(i => i.Status);

        builder.HasOne<IngredientCategory>()
            .WithMany()
            .HasForeignKey(i => i.CategoryId)
            .OnDelete(DeleteBehavior.Restrict); // категорію з інгредієнтами видалити не можна

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(i => i.SuggestedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<Ingredient>()
            .WithMany()
            .HasForeignKey(i => i.MergedIntoId)
            .OnDelete(DeleteBehavior.Restrict);

        // Багато-до-багатьох через таблицю IngredientAllergens (IngredientId, AllergenId)
        builder.HasMany(i => i.Allergens)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "IngredientAllergens",
                right => right.HasOne<Allergen>().WithMany().HasForeignKey("AllergenId").OnDelete(DeleteBehavior.Restrict),
                left => left.HasOne<Ingredient>().WithMany().HasForeignKey("IngredientId").OnDelete(DeleteBehavior.Cascade),
                join => join.HasKey("IngredientId", "AllergenId"));
        builder.Navigation(i => i.Allergens).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
