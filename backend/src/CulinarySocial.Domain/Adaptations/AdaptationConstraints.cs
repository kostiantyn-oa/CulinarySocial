namespace CulinarySocial.Domain.Adaptations;

/// <summary>Обмеження «Моїх версій» — одне джерело для домену, БД і валідаторів.</summary>
public static class AdaptationConstraints
{
    /// <summary>Назву показує позначка на відгуку: «Адаптовано: без горіхів» — тож коротка</summary>
    public const int TitleMaxLength = 100;
    public const int NotesMaxLength = 2000;
    public const int CommentMaxLength = 500;
    public const int MaxPerUser = 200;
}
