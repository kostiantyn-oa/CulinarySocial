using CulinarySocial.Application.Features.Menus;
using Shouldly;

namespace CulinarySocial.Application.Tests.Common;

public sealed class DtoNamesTests
{
    /// <summary>
    /// Swagger називає схему за коротким ім'ям типу: два різні SaveStateDto в різних просторах імен
    /// дають помилку 500 на swagger.json, хоча проєкт збирається.
    /// </summary>
    [Fact]
    public void PublicDtoNames_AreUnique()
    {
        var duplicates = typeof(MenuSetDto).Assembly.GetExportedTypes()
            .Where(t => t.Name.EndsWith("Dto", StringComparison.Ordinal) || t.Name.EndsWith("Result", StringComparison.Ordinal))
            .GroupBy(t => t.Name)
            .Where(g => g.Count() > 1)
            .Select(g => string.Join(" і ", g.Select(t => t.FullName)))
            .ToList();

        string.Join("; ", duplicates).ShouldBe(string.Empty);
    }
}
