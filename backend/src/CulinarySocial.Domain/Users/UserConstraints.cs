namespace CulinarySocial.Domain.Users;

/// <summary>Обмеження полів — одне джерело для конфігурації БД і валідаторів.</summary>
public static class UserConstraints
{
    public const int EmailMaxLength = 254;
    public const int UserNameMinLength = 3;
    public const int UserNameMaxLength = 30;
    public const int DisplayNameMaxLength = 100;
    public const int PasswordHashMaxLength = 500;
    public const int GoogleIdMaxLength = 255;
    public const int BioMaxLength = 500;
    public const int CityMaxLength = 100;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    public const int SocialLinkUrlMaxLength = 300;
    public const int MaxDislikedIngredients = 30;

    /// <summary>Скільки днів після видалення акаунт можна відновити входом</summary>
    public const int RestoreDays = 30;
}
