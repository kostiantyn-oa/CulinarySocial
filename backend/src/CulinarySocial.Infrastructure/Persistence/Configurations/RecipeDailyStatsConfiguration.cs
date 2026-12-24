using CulinarySocial.Domain.Recipes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class RecipeDailyStatsConfiguration : IEntityTypeConfiguration<RecipeDailyStats>
{
    public void Configure(EntityTypeBuilder<RecipeDailyStats> builder)
    {
        builder.ToTable("RecipeDailyStats");
        builder.HasKey(s => new { s.RecipeId, s.Date });
        builder.HasOne<Recipe>().WithMany().HasForeignKey(s => s.RecipeId).OnDelete(DeleteBehavior.Cascade);
    }
}
