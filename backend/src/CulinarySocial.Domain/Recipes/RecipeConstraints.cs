namespace CulinarySocial.Domain.Recipes;

/// <summary>Обмеження рецепта — одне джерело для домену, БД і валідаторів.</summary>
public static class RecipeConstraints
{
    public const int TitleMaxLength = 150;
    public const int SlugMaxLength = 170; // назва + суфікс «-2»
    public const int DescriptionMaxLength = 500;
    public const int GroupTitleMaxLength = 100;
    public const int NoteMaxLength = 200;
    public const int StepTextMaxLength = 2000;
    public const int HtmlMaxLength = 20_000;
    public const int VideoUrlMaxLength = 300;

    public const int MaxGroups = 10;
    public const int MaxIngredients = 60;
    public const int MaxSteps = 40;
    public const int MaxGalleryImages = 10;
    public const int MaxTags = 10;

    /// <summary>Скільки своїх рецептів кухар може позначити фірмовими</summary>
    public const int MaxSignatureRecipes = 5;

    public const int MinServings = 1;
    public const int MaxServings = 100;
    public const int MaxMinutes = 7 * 24 * 60; // тиждень (маринування, ферментація)
    public const int MaxTimerSeconds = 24 * 60 * 60;
    public const decimal MaxAmount = 100_000m;
}
