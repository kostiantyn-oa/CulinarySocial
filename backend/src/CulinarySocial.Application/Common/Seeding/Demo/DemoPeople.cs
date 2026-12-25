using CulinarySocial.Domain.Chefs;
using CulinarySocial.Domain.Users;

namespace CulinarySocial.Application.Common.Seeding.Demo;

public static partial class DemoData
{
    public const string Olena = "olena.kovalchuk";
    public const string Markiian = "markiian.dziuba";
    public const string Sofiia = "sofiia.melnyk";
    public const string Taras = "taras.hnatiuk";
    public const string Iryna = "iryna.bondar";
    public const string Andrii = "andrii.savchuk";
    public const string Nataliia = "nataliia.lysenko";
    public const string Dmytro = "dmytro.koval";
    public const string Yuliia = "yuliia.tkach";
    public const string Bohdan = "bohdan.moroz";
    public const string Kateryna = "kateryna.shevchuk";
    public const string Oleh = "oleh.petrenko";

    /// <summary>Вигадані люди: чотири кухарі, двоє авторів-аматорів і шестеро читачів.</summary>
    public static readonly IReadOnlyList<DemoUser> Users =
    [
        new(Olena, "Олена Ковальчук", "Полтава",
            "Готую українську кухню так, як навчила бабуся, і записую рецепти, які ніхто в родині не записував.", 210,
            new([ChefSpecialization.Ukrainian, ChefSpecialization.Soups], "15 років на кухні, з них 7 — шеф-кухарка", "Ресторан домашньої кухні, Полтава")),
        new(Markiian, "Маркіян Дзюба", "Львів",
            "Кондитер. Вірю, що добрий сирник важливіший за складний торт. Пояснюю випічку без таємниць.", 190,
            new([ChefSpecialization.Baking, ChefSpecialization.Desserts], "10 років у кондитерських цехах Львова", "Власна кондитерська, Львів")),
        new(Sofiia, "Софія Мельник", "Київ",
            "Рослинна кухня без нудьги: прості продукти, багато спецій і жодних моралей за столом.", 175,
            new([ChefSpecialization.Vegan, ChefSpecialization.Healthy, ChefSpecialization.Salads], "8 років, спеціалізація — рослинна кухня", "Кафе рослинної кухні, Київ"),
            Diets: [Diet.Vegan]),
        new(Taras, "Тарас Гнатюк", "Одеса",
            "Риба, м'ясо, вогонь. Виріс біля моря, тож мідії вмію готувати раніше, ніж борщ.", 160,
            new([ChefSpecialization.Fish, ChefSpecialization.Meat, ChefSpecialization.Grill], "12 років, працював на суднах і в рибних ресторанах", "Рибний ресторан, Одеса")),

        new(Iryna, "Ірина Бондар", "Вінниця",
            "Мама двох дітей. Готую швидко, щоб з'їли всі, навіть той, хто «не їсть цибулю».", 140, Allergens: ["nuts"]),
        new(Andrii, "Андрій Савчук", "Харків",
            "Студент. Одна пательня, один ніж і бажання нормально поїсти.", 120),

        new(Nataliia, "Наталія Лисенко", "Черкаси", "Люблю пекти на вихідних і роздавати сусідам.", 130),
        new(Dmytro, "Дмитро Коваль", "Дніпро", "Відповідаю в родині за м'ясо й гриль.", 115),
        new(Yuliia, "Юлія Ткач", "Івано-Франківськ", "Вегетаріанка. Шукаю нові супи.", 100, Diets: [Diet.Vegetarian]),
        new(Bohdan, "Богдан Мороз", "Тернопіль", "Вчуся готувати з нуля, чесно пишу, що не вийшло.", 90),
        new(Kateryna, "Катерина Шевчук", "Житомир", "Готую для великої родини, завжди множу рецепт на два.", 80),
        new(Oleh, "Олег Петренко", "Ужгород", "Колекціоную рецепти з подорожей.", 60),
    ];

    /// <summary>Читачі без біографій: дивляться, лайкають і зберігають.</summary>
    public static readonly IReadOnlyList<DemoUser> Readers =
    [
        new("oksana.rudenko", "Оксана Руденко", "Львів", "", 150),
        new("mykola.boiko", "Микола Бойко", "Київ", "", 145),
        new("viktoriia.kravets", "Вікторія Кравець", "Луцьк", "", 138),
        new("serhii.marchenko", "Сергій Марченко", "Суми", "", 126),
        new("tetiana.oliinyk", "Тетяна Олійник", "Рівне", "", 118),
        new("maksym.poliakov", "Максим Поляков", "Запоріжжя", "", 110),
        new("anna.hrytsenko", "Анна Гриценко", "Чернівці", "", 97),
        new("vasyl.romaniuk", "Василь Романюк", "Коломия", "", 88),
        new("daryna.fedorenko", "Дарина Федоренко", "Київ", "", 82),
        new("ihor.stetsenko", "Ігор Стеценко", "Хмельницький", "", 74),
        new("liliia.pavlenko", "Лілія Павленко", "Миколаїв", "", 66),
        new("roman.zakharchuk", "Роман Захарчук", "Ужгород", "", 58),
        new("solomiia.hnativ", "Соломія Гнатів", "Дрогобич", "", 49),
        new("artem.vlasenko", "Артем Власенко", "Кропивницький", "", 41),
        new("polina.kuzmenko", "Поліна Кузьменко", "Чернігів", "", 33),
        new("nazar.levchuk", "Назар Левчук", "Калуш", "", 25),
        new("zlata.ostapenko", "Злата Остапенко", "Біла Церква", "", 16),
        new("yevhen.chornyi", "Євген Чорний", "Херсон", "", 9),
    ];

    /// <summary>Заявка в черзі модератора: є що показати на сторінці модерації.</summary>
    public static readonly DemoVerification Verification = new(Iryna, 1,
        "Веду домашню кухню для дітей уже дев'ять років, два роки проводжу кулінарні заняття для дошкільнят у Вінниці. "
        + "Хочу писати про дитяче харчування без цукру та примусу і складати сети меню для сімей.");
}
