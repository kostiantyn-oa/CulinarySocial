using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using CulinarySocial.Application.Common.Interfaces;
using CulinarySocial.Domain.Assistant;

namespace CulinarySocial.Infrastructure.Assistant;

/// <summary>
/// Mock для щоденної розробки: без мережі, ключа й витрати квоти. Відповідає за тими самими схемами,
/// тож ліміти, кеш, перевірка й журнал працюють по-справжньому. Навмисно не зважає на алергени
/// зі запиту — видно, як небезпечні заміни відкидає код.
/// </summary>
public sealed class FakeAiAssistantClient : IAiAssistantClient
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(700); // щоб було видно індикатор
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <param name="UnitAmount">Кількість в одиниці Unit на одну штуку оригіналу; null — як в оригіналі</param>
    private sealed record Option(string Name, string Effect, decimal? UnitAmount = null, string? Unit = null);

    private static readonly (string Keyword, Option[] Options)[] Map =
    [
        ("масло вершкове", [new("Олія кокосова", "Випічка буде трохи щільнішою, з легким кокосовим ароматом."), new("Олія оливкова", "Візьміть трохи менше: смак стане виразнішим, а тісто — м'якшим.")]),
        ("згущене молоко", [new("Кленовий сироп", "Солодкість збережеться, але крем буде рідшим.")]),
        ("молоко", [new("Вівсяне молоко", "Смак м'який, злегка солодкавий; консистенція майже така сама."), new("Соєве молоко", "Найближче за вмістом білка, добре тримає тісто."), new("Кокосове молоко", "Страва стане ніжнішою, з'явиться кокосова нотка.")]),
        ("вершки", [new("Кокосове молоко", "Зберігає кремову текстуру; дає легкий кокосовий присмак.")]),
        ("сметана", [new("Кокосове молоко", "Додайте краплю лимонного соку, щоб повернути кислинку.")]),
        ("кефір", [new("Вівсяне молоко", "Додайте чайну ложку оцту: тісту потрібна кислота.")]),
        ("йогурт", [new("Кокосове молоко", "Густота схожа, але бракуватиме кислинки.")]),
        ("сир", [new("Тофу", "Нейтральний на смак, тож додайте солі та спецій."), new("Кешью", "Подрібніть до крему: вийде м'який вершковий смак.")]),
        ("яйце", [new("Насіння льону", "Змеліть, залийте водою 1:3 і дайте загуснути; тісто буде щільнішим.", 1m, "ст. л."), new("Банан", "Добре зв'язує тісто, але додає солодкості.", 0.5m, "шт.")]),
        ("борошно", [new("Борошно рисове", "Тісто крихкіше, тож замішуйте недовго."), new("Борошно гречане", "Насичений горіховий смак і темніший колір."), new("Борошно кукурудзяне", "Солодкуватий смак, зерниста текстура.")]),
        ("макарони", [new("Рис", "Інша текстура, але соус вбирає так само добре.")]),
        ("мед", [new("Кленовий сироп", "М'якша солодкість і карамельна нотка.")]),
        ("цукор", [new("Сироп агави", "Солодший за цукор: візьміть на чверть менше."), new("Банан", "Природна солодкість і волога текстура.")]),
        ("горіх", [new("Насіння соняшнику", "Хрусткість залишиться, смак стане м'якшим."), new("Мигдаль", "Дуже схожа текстура й ніжніший смак.")]),
        ("бекон", [new("Печериці", "Обсмажте до хрусту з паприкою — буде копчена нотка.")]),
        ("курк", [new("Тофу", "Замаринуйте заздалегідь: сам він майже без смаку."), new("Нут", "Ситно й текстурно, готувати трохи довше.")]),
        ("куряч", [new("Тофу", "Замаринуйте заздалегідь: сам він майже без смаку."), new("Печериці", "М'ясиста текстура й насичений смак.")]),
        ("свинина", [new("Печериці", "М'ясиста текстура й насичений смак."), new("Нут", "Ситно, але смак нейтральніший.")]),
        ("яловичина", [new("Печериці", "М'ясиста текстура й насичений смак."), new("Квасоля", "Ситно, добре вбирає спеції.")]),
        ("фарш", [new("Сочевиця", "Схожа текстура; додайте більше спецій.")]),
    ];

    public bool IsMock => true;
    public string Model => "mock";

    public async Task<AiCompletion> CompleteAsync(AiPrompt prompt, CancellationToken cancellationToken)
    {
        await Task.Delay(Delay, cancellationToken);
        var payload = JsonNode.Parse(prompt.Payload)!;
        var answer = prompt.Type switch
        {
            AiRequestType.Substitute => Substitute(payload),
            AiRequestType.DietAdapt => DietAdapt(payload),
            AiRequestType.ScalingTips => ScalingTips(payload),
            AiRequestType.Ask => Ask(payload),
            AiRequestType.SearchByDescription => SearchByDescription(payload),
            AiRequestType.ParseIngredients => Products(FindProducts(payload, payload["text"]!.GetValue<string>())),
            AiRequestType.RecognizePhoto => Products(["Молоко", "Яйце куряче", "Сир твердий", "Помідор", "Масло вершкове", "Кімчі"]), // «Кімчі» — немає в довіднику
            _ => throw new AiClientException(AiFailure.Misconfigured, $"Mock не підтримує сценарій {prompt.Type}."),
        };
        return new AiCompletion(answer.ToJsonString(Json), Model, 0);
    }

    private static JsonObject Substitute(JsonNode payload)
    {
        var target = payload["target"]!.GetValue<int>();
        return new JsonObject { ["options"] = OptionsFor(Ingredients(payload).First(i => Number(i) == target)) };
    }

    private static JsonObject DietAdapt(JsonNode payload)
    {
        var all = Ingredients(payload).ToList();
        var targets = payload["replace"] is JsonArray numbers
            ? all.Where(i => numbers.Any(n => n!.GetValue<int>() == Number(i)))
            : all.Where(i => new[] { "масло", "цукор", "сметана", "вершки" }.Any(Name(i).Contains)).DefaultIfEmpty(all[0]).Take(2); // «легша»
        return new JsonObject
        {
            ["items"] = new JsonArray(targets
                .Select(i => (JsonNode)new JsonObject { ["n"] = Number(i), ["options"] = OptionsFor(i) }).ToArray()),
            ["notes"] = "Тестова відповідь: спершу приготуйте маленьку порцію й перевірте, чи не потрібно більше рідини або спецій.",
        };
    }

    private static JsonObject ScalingTips(JsonNode payload)
    {
        var target = payload["targetServings"]!.GetValue<int>();
        var bigger = target > payload["recipe"]!["servings"]!.GetValue<int>();
        return new JsonObject
        {
            ["tips"] = new JsonArray(
                bigger ? "Готуйте двома партіями або візьміть більший посуд: шар має бути такої самої товщини." : "Візьміть менший посуд, щоб страва не вийшла надто тонкою.",
                bigger ? "Час приготування зросте не пропорційно: перевіряйте готовність на 10–15 хвилин пізніше." : "Почніть перевіряти готовність на третину раніше.",
                "Спеції та сіль додавайте поступово: спершу дві третини від перерахованої кількості, решту — на смак."),
        };
    }

    private static JsonObject Ask(JsonNode payload)
    {
        var question = payload["question"]!.GetValue<string>();
        var title = payload["recipe"]!["title"]!.GetValue<string>();
        var remembered = payload["history"]!.AsArray().Count;
        var offTopic = new[] { "погод", "політик", "футбол", "курс", "код" }.Any(question.ToLowerInvariant().Contains);
        return new JsonObject
        {
            ["answer"] = offTopic
                ? $"Я допомагаю лише з кулінарією. Запитайте щось про «{title}»."
                : $"Тестова відповідь на «{question}» щодо страви «{title}». Попередніх реплік у розмові: {remembered}. Справжня порада з'явиться, коли ввімкнемо OpenRouter.",
        };
    }

    /// <summary>Дуже спрощений «переклад» опису на фільтри — за ключовими словами.</summary>
    private static JsonObject SearchByDescription(JsonNode payload)
    {
        var text = payload["text"]!.GetValue<string>().ToLowerInvariant();
        string? Code(string list) => payload[list]!.AsArray()
            .Where(x => !x!["name"]!.GetValue<string>().StartsWith("На ", StringComparison.Ordinal)) // «швидкий» — це про час, а не тег
            .Where(x => Words(x!["name"]!.GetValue<string>()).Any(w => w.Length > 3 && text.Contains(Stem(w))))
            .Select(x => x!["code"]!.GetValue<string>())
            .FirstOrDefault();

        // «без …» — усе після цього слова до коми вважаємо виключенням
        var without = string.Join(' ', text.Split("без ").Skip(1).Select(p => p.Split(',', ' ')[0]));
        var wanted = string.Join(' ', text.Split("без ").Select((p, i) => i == 0 ? p : p[p.Split(',', ' ')[0].Length..]));
        var diets = new JsonArray();
        if (text.Contains("веган")) diets.Add("Vegan");
        if (text.Contains("вегетаріан")) diets.Add("Vegetarian");
        if (without.Contains("глютен")) diets.Add("GlutenFree");
        if (without.Contains("лактоз") || without.Contains("молок") || without.Contains("молоч")) diets.Add("LactoseFree");

        var minutes = System.Text.RegularExpressions.Regex.Match(text, @"(\d+)\s*хв");
        return new JsonObject
        {
            ["q"] = null,
            ["category"] = Code("categories"),
            ["cuisine"] = Code("cuisines"),
            ["tag"] = Code("tags"),
            ["difficulty"] = text.Contains("прост") || text.Contains("легк") ? "Easy" : null,
            ["maxMinutes"] = minutes.Success ? int.Parse(minutes.Groups[1].Value) : text.Contains("швидк") ? 30 : null,
            ["diet"] = diets,
            ["withoutAllergens"] = new JsonArray(without.Contains("горіх") ? ["nuts"] : []),
            ["include"] = ToArray(FindProducts(payload, wanted)),
            ["exclude"] = ToArray(diets.Count > 0 || without.Contains("горіх") ? [] : FindProducts(payload, without)),
        };
    }

    /// <summary>Продукти, перше слово назви яких (без закінчення) є в тексті: «масла» → «Масло вершкове».</summary>
    private static List<string> FindProducts(JsonNode payload, string text)
    {
        var words = Words(text).ToList();
        return payload["products"]!.AsArray().Select(p => p!.GetValue<string>())
            .Where(p => words.Any(w => w.StartsWith(Stem(Words(p).First()), StringComparison.Ordinal)))
            .GroupBy(p => Stem(Words(p).First()))
            .Select(g => g.MinBy(p => p.Length)!)
            .Take(10)
            .ToList();
    }

    private static IEnumerable<string> Words(string text)
        => text.ToLowerInvariant().Split([' ', ',', '.', ';', '\n', '(', ')', '-'], StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 2);
    private static string Stem(string word) => word.Length <= 4 ? word[..3] : word[..^2];
    private static JsonArray ToArray(IEnumerable<string> names) => new(names.Select(n => (JsonNode)n).ToArray());
    private static JsonObject Products(IEnumerable<string> names) => new() { ["products"] = ToArray(names) };

    private static JsonArray OptionsFor(JsonNode ingredient)
    {
        var name = Name(ingredient);
        var amount = ingredient["amount"]?.GetValue<decimal>();
        var unit = ingredient["unit"]?.GetValue<string>();
        var options = Map.FirstOrDefault(m => name.Contains(m.Keyword)).Options
            // невідомий випадок: продукт не з довідника — видно, як виглядає попередження
            ?? [new Option("Домашня рослинна суміш", "Тестова відповідь: смак зміниться помітно, тож почніть із половини кількості.")];

        return new JsonArray(options.Select(o =>
        {
            var changeUnit = o.UnitAmount is not null && amount is not null;
            return (JsonNode)new JsonObject
            {
                ["name"] = o.Name,
                ["amount"] = changeUnit ? amount * o.UnitAmount : amount,
                ["unit"] = changeUnit ? o.Unit : unit,
                ["effect"] = o.Effect,
            };
        }).ToArray());
    }

    private static IEnumerable<JsonNode> Ingredients(JsonNode payload) => payload["recipe"]!["ingredients"]!.AsArray().OfType<JsonNode>();
    private static int Number(JsonNode ingredient) => ingredient["n"]!.GetValue<int>();
    private static string Name(JsonNode ingredient) => ingredient["name"]!.GetValue<string>().ToLowerInvariant();
}
