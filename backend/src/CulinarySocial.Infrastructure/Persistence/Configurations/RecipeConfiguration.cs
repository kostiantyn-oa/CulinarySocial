using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Media;
using CulinarySocial.Domain.Recipes;
using CulinarySocial.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CulinarySocial.Infrastructure.Persistence.Configurations;

internal sealed class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("Recipes");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Title).HasMaxLength(RecipeConstraints.TitleMaxLength).IsRequired();
        builder.Property(r => r.Slug).HasMaxLength(RecipeConstraints.SlugMaxLength).IsRequired();
        builder.HasIndex(r => r.Slug).IsUnique();
        builder.Property(r => r.Description).HasMaxLength(RecipeConstraints.DescriptionMaxLength);
        builder.Property(r => r.VideoUrl).HasMaxLength(RecipeConstraints.VideoUrlMaxLength);
        builder.Property(r => r.TipsHtml).HasColumnName("Tips");   // назви колонок — як у специфікації
        builder.Property(r => r.StoryHtml).HasColumnName("Story");
        builder.Property(r => r.Difficulty).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.RatingAverage).HasPrecision(3, 2);
        builder.Property(r => r.AllergenSlugs).HasColumnType("text[]");

        builder.Ignore(r => r.AllIngredients);
        builder.Ignore(r => r.TotalMinutes);
        builder.Ignore(r => r.WasEverPublished);

        // Каталог: опубліковані за датою, фільтри за автором/категорією/кухнею
        builder.HasIndex(r => new { r.Status, r.PublishedAt });
        builder.HasIndex(r => r.AuthorId);
        builder.HasIndex(r => r.CategoryId);
        builder.HasIndex(r => r.CuisineId);
        // Пошук, стійкий до одруківок (pg_trgm), і фільтр «без алергенів» по масиву (оператор &&)
        builder.HasIndex(r => r.Title, "IX_Recipes_Title_Trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
        builder.HasIndex(r => r.Description, "IX_Recipes_Description_Trgm").HasMethod("gin").HasOperators("gin_trgm_ops");
        builder.HasIndex(r => r.AllergenSlugs).HasMethod("gin");

        builder.HasOne<User>().WithMany().HasForeignKey(r => r.AuthorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MediaFile>().WithMany().HasForeignKey(r => r.CoverId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Cuisine>().WithMany().HasForeignKey(r => r.CuisineId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Category>().WithMany().HasForeignKey(r => r.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(r => r.IngredientGroups).WithOne().HasForeignKey(g => g.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.IngredientGroups).HasField("_groups").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(r => r.Steps).WithOne().HasForeignKey(s => s.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Steps).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(r => r.Images).WithOne().HasForeignKey(i => i.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Images).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(r => r.Tags).WithOne().HasForeignKey(t => t.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class RecipeIngredientGroupConfiguration : IEntityTypeConfiguration<RecipeIngredientGroup>
{
    public void Configure(EntityTypeBuilder<RecipeIngredientGroup> builder)
    {
        builder.ToTable("RecipeIngredientGroups");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Title).HasMaxLength(RecipeConstraints.GroupTitleMaxLength);

        builder.HasMany(g => g.Ingredients).WithOne().HasForeignKey(i => i.GroupId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(g => g.Ingredients).HasField("Items").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class RecipeIngredientConfiguration : IEntityTypeConfiguration<RecipeIngredient>
{
    public void Configure(EntityTypeBuilder<RecipeIngredient> builder)
    {
        builder.ToTable("RecipeIngredients");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Amount).HasPrecision(12, 3);
        builder.Property(i => i.Note).HasMaxLength(RecipeConstraints.NoteMaxLength);
        builder.HasIndex(i => i.IngredientId); // пошук рецептів за інгредієнтом / залишками

        // Інгредієнт довідника, що використовується в рецептах, видалити не можна (лише об'єднати)
        builder.HasOne<Ingredient>().WithMany().HasForeignKey(i => i.IngredientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Unit>().WithMany().HasForeignKey(i => i.UnitId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RecipeStepConfiguration : IEntityTypeConfiguration<RecipeStep>
{
    public void Configure(EntityTypeBuilder<RecipeStep> builder)
    {
        builder.ToTable("RecipeSteps");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Text).HasMaxLength(RecipeConstraints.StepTextMaxLength).IsRequired();
        builder.HasOne<MediaFile>().WithMany().HasForeignKey(s => s.ImageId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class RecipeImageConfiguration : IEntityTypeConfiguration<RecipeImage>
{
    public void Configure(EntityTypeBuilder<RecipeImage> builder)
    {
        builder.ToTable("RecipeImages");
        builder.HasKey(i => new { i.RecipeId, i.MediaId });
        builder.HasOne<MediaFile>().WithMany().HasForeignKey(i => i.MediaId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RecipeTagConfiguration : IEntityTypeConfiguration<RecipeTag>
{
    public void Configure(EntityTypeBuilder<RecipeTag> builder)
    {
        builder.ToTable("RecipeTags");
        builder.HasKey(t => new { t.RecipeId, t.TagId });
        builder.HasIndex(t => t.TagId);
        builder.HasOne<Tag>().WithMany().HasForeignKey(t => t.TagId).OnDelete(DeleteBehavior.Cascade);
    }
}
