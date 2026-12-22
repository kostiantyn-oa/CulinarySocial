using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Shopping;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class ShoppingListItemConfiguration : IEntityTypeConfiguration<ShoppingListItem>
{
    public void Configure(EntityTypeBuilder<ShoppingListItem> builder)
    {
        builder.ToTable("ShoppingListItems", t => t.HasCheckConstraint(
            "CK_ShoppingListItems_IngredientOrText", "num_nonnulls(\"IngredientId\", \"CustomText\") = 1"));
        builder.Property(i => i.CustomText).HasMaxLength(ShoppingListItem.CustomTextMaxLength);
        builder.Property(i => i.Amount).HasPrecision(12, 3);
        builder.HasIndex(i => i.UserId);

        builder.HasOne<User>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Ingredient>().WithMany().HasForeignKey(i => i.IngredientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Unit>().WithMany().HasForeignKey(i => i.UnitId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ShoppingListSourceConfiguration : IEntityTypeConfiguration<ShoppingListSource>
{
    public void Configure(EntityTypeBuilder<ShoppingListSource> builder)
    {
        builder.ToTable("ShoppingListSources");
        builder.HasKey(s => new { s.UserId, s.RecipeId });
        builder.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Recipe>().WithMany().HasForeignKey(s => s.RecipeId).OnDelete(DeleteBehavior.Cascade);
    }
}
