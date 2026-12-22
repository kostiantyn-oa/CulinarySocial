namespace CulinarySocial.Domain.Reviews;

public static class ReviewConstraints
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int TextMaxLength = 2000;
    public const int ReplyMaxLength = 1000;
    /// <summary>Відгук і фотозвіт — одна сутність: до 5 необов'язкових фото (специфікація)</summary>
    public const int MaxPhotos = 5;
}
