using CulinarySocial.Domain.Collections;
using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class CollectionConfiguration : IEntityTypeConfiguration<Collection>
{
    public void Configure(EntityTypeBuilder<Collection> builder)
    {
        builder.ToTable("Collections");
        builder.Property(c => c.Name).HasMaxLength(CollectionConstraints.NameMaxLength).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(CollectionConstraints.DescriptionMaxLength);

        builder.HasIndex(c => c.UserId);
        // «Збережене» — рівно одне на користувача, навіть якщо два запити створюють його одночасно
        builder.HasIndex(c => c.UserId, "IX_Collections_UserId_Default").IsUnique().HasFilter("\"IsDefault\"");

        builder.HasOne<User>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MediaFile>().WithMany().HasForeignKey(c => c.CoverId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class CollectionRecipeConfiguration : IEntityTypeConfiguration<CollectionRecipe>
{
    public void Configure(EntityTypeBuilder<CollectionRecipe> builder)
    {
        builder.ToTable("CollectionRecipes");
        builder.HasKey(x => new { x.CollectionId, x.RecipeId });
        builder.HasIndex(x => new { x.RecipeId, x.AddedAt }); // лічильник збережень і «популярне за тиждень»

        builder.HasOne<Collection>().WithMany().HasForeignKey(x => x.CollectionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Recipe>().WithMany().HasForeignKey(x => x.RecipeId).OnDelete(DeleteBehavior.Cascade);
    }
}
