using CulinarySocial.Domain.Adaptations;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class RecipeAdaptationConfiguration : IEntityTypeConfiguration<RecipeAdaptation>
{
    public void Configure(EntityTypeBuilder<RecipeAdaptation> builder)
    {
        builder.ToTable("RecipeAdaptations");
        builder.Property(a => a.Title).HasMaxLength(AdaptationConstraints.TitleMaxLength).IsRequired();
        builder.Property(a => a.Notes).HasMaxLength(AdaptationConstraints.NotesMaxLength);
        builder.HasIndex(a => new { a.UserId, a.CreatedAt });
        builder.HasIndex(a => a.RecipeId);

        builder.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Recipe>().WithMany().HasForeignKey(a => a.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(a => a.Replacements).WithOne().HasForeignKey(r => r.AdaptationId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(a => a.Replacements).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class AdaptationReplacementConfiguration : IEntityTypeConfiguration<AdaptationReplacement>
{
    public void Configure(EntityTypeBuilder<AdaptationReplacement> builder)
    {
        builder.ToTable("AdaptationReplacements");
        builder.Property(r => r.Amount).HasPrecision(12, 3);
        builder.Property(r => r.Comment).HasMaxLength(AdaptationConstraints.CommentMaxLength);
        // Одна заміна на інгредієнт рецепта
        builder.HasIndex(r => new { r.AdaptationId, r.OriginalRecipeIngredientId }).IsUnique().HasFilter("\"OriginalRecipeIngredientId\" IS NOT NULL");

        // Автор прибрав інгредієнт — заміна лишається без оригіналу, а не зникає непомітно
        builder.HasOne<RecipeIngredient>().WithMany().HasForeignKey(r => r.OriginalRecipeIngredientId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Ingredient>().WithMany().HasForeignKey(r => r.NewIngredientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Unit>().WithMany().HasForeignKey(r => r.UnitId).OnDelete(DeleteBehavior.Restrict);
    }
}
