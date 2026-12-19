namespace CulinarySocial.Application.Common.Media;

public static class MediaPaths
{
    /// <summary>
    /// «2026/12/{id}.webp»: розкладка за роками й місяцями (щоб не було сотень тисяч файлів в одній папці),
    /// а ім'я — Guid, який неможливо вгадати перебором.
    /// </summary>
    public static string Create(Guid id, DateTimeOffset now) => $"{now.Year:D4}/{now.Month:D2}/{id:N}.webp";
}
