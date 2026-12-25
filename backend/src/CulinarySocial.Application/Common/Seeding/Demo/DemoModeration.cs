using CulinarySocial.Domain.Comments;
using CulinarySocial.Domain.Dictionaries;
using CulinarySocial.Domain.Moderation;

namespace CulinarySocial.Application.Common.Seeding.Demo;

/// <summary>
/// Наповнення черг модератора: спам у коментарях, скарга на категорію, скарга на профіль і дві пропозиції інгредієнтів
/// (одну варто об'єднати з «Перець чорний мелений», другу — схвалити).
/// </summary>
public static class DemoModeration
{
    public const string BorshchTitle = "Борщ полтавський із галушками";
    public const string KulishTitle = "Куліш козацький";
    public const string SpammerUserName = "nazar.levchuk";
    public static readonly IReadOnlyList<string> SuggestedIngredients = ["Перець мелений чорний", "Топінамбур"];

    /// <param name="users">Ім'я користувача → id</param>
    /// <returns>Сутність і дата створення</returns>
    public static List<(object Entity, DateTimeOffset CreatedAt)> Build(
        IReadOnlyDictionary<string, Guid> users, Guid borshchId, Guid kulishId, IReadOnlySet<string> existingIngredients, DateTimeOffset now)
    {
        var rows = new List<(object, DateTimeOffset)>();

        var spam = Comment.ForRecipe(borshchId, users[SpammerUserName], "Заробіток від 3000 грн на день без вкладень! Пишіть у телеграм, кількість місць обмежена.");
        rows.Add((spam, now.AddHours(-9)));
        Report(DemoData.Olena, ModerationTargetType.Comment, spam.Id, ReportReason.Spam, null, 8);
        Report(DemoData.Kateryna, ModerationTargetType.Comment, spam.Id, ReportReason.Spam, "Той самий текст бачила ще під двома рецептами.", 6);
        Report(DemoData.Bohdan, ModerationTargetType.Comment, spam.Id, ReportReason.Offensive, null, 3);
        Report(DemoData.Dmytro, ModerationTargetType.User, users[SpammerUserName], ReportReason.Spam, "Акаунт лише для реклами.", 5);
        Report(DemoData.Yuliia, ModerationTargetType.Recipe, kulishId, ReportReason.WrongCategory, "Це радше каша, ніж суп.", 26);

        rows.AddRange(SuggestedIngredients.Where(name => !existingIngredients.Contains(name))
            .Select((name, i) => ((object)Ingredient.Suggest(name, users[i == 0 ? DemoData.Andrii : DemoData.Sofiia]), now.AddHours(-20 + i))));
        return rows;

        void Report(string from, ModerationTargetType type, Guid id, ReportReason reason, string? comment, int hoursAgo)
            => rows.Add((new Report(users[from], type, id, reason, comment, now.AddHours(-hoursAgo)), now.AddHours(-hoursAgo)));
    }
}
