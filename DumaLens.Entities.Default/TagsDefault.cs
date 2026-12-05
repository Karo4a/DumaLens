using DumaLens.Entities.Contracts.Enums;
using DumaLens.Entities.ValidationConstants;

namespace DumaLens.Entities.Default;

/// <summary>
/// Стартовый набор редакционных тегов (18-initial-tags.md, §5.2)
/// </summary>
/// <remarks>
/// Пятнадцать наблюдаемых тегов в трёх действующих аспектах; три экспериментальных
/// (миграция, СВО и прифронтовые регионы, перераспределение полномочий) привязываются
/// только вручную до замера точности правил. Идентификаторы фиксированы: seed применяется
/// через HasData и не должен меняться между миграциями.
/// </remarks>
public static class TagsDefault
{
    /// <summary>
    /// Точное число тегов начального набора
    /// </summary>
    public const int InitialTagCount = 15;

    /// <summary>
    /// Число экспериментальных тегов начального набора
    /// </summary>
    public const int ExperimentalTagCount = 3;

    /// <summary>
    /// Теги начального набора, упорядоченные по аспектам
    /// </summary>
    public static readonly IReadOnlyList<Tag> Entities =
    [
        Create("fines", "Штрафы", TagAspect.Instrument, "Вводит, меняет или отменяет штрафы и иные денежные взыскания", false, "f0297559-11b8-5e22-bc2f-5c2830e617fc"),
        Create("prohibitions", "Запреты", TagAspect.Instrument, "Вводит запрет, недопущение или ограничение деятельности", false, "da99562a-ca8a-5e1b-8700-2a830622b932"),
        Create("licensing", "Лицензирование", TagAspect.Instrument, "Вводит или меняет лицензии, разрешения, аккредитацию", false, "f20f3702-b7b6-515f-b34a-ac399ddfaa29"),
        Create("taxes", "Налоги и сборы", TagAspect.Instrument, "Меняет налоги, сборы, взносы", false, "85c5d300-80d1-552c-8b90-ec437d80a507"),
        Create("subsidies", "Льготы и субсидии", TagAspect.Instrument, "Вводит льготы, субсидии, компенсации, преференции", false, "6c222ac1-0a2e-522d-825e-8c8c6624dee5"),
        Create("budget-spending", "Бюджетные расходы", TagAspect.Instrument, "Меняет бюджетные расходы, трансферты, финансирование", false, "ab2be747-1ceb-56a3-a887-1c054404d859"),
        Create("alcohol-tobacco", "Алкоголь и табак", TagAspect.Subject, "Оборот, реклама, потребление алкоголя и табака", false, "6abe6444-43d5-507c-bed7-0421de04e993"),
        Create("housing", "ЖКХ и жильё", TagAspect.Subject, "Жилищные отношения, коммунальные услуги, управление домами", false, "37e3d03d-b0e4-5e03-8f99-2aff71f7c41b"),
        Create("ecology", "Экология", TagAspect.Subject, "Охрана окружающей среды, природные ресурсы, лес, вода", false, "a4ffd605-21b9-5e53-97c8-05c2aa61d521"),
        Create("digital-data", "Цифровые данные", TagAspect.Subject, "Персональные данные, информационные системы, ИИ, идентификация", false, "d4769803-b17f-5b66-9056-9ca7c61387c5"),
        Create("migration", "Миграция", TagAspect.Subject, "Миграционный учёт, иностранные граждане, разрешения на пребывание", true, "7d76a000-5d08-5be9-a925-080e1eb64ad2"),
        Create("frontline-regions", "СВО и прифронтовые регионы", TagAspect.Subject, "Законопроекты, прямо упоминающие СВО, ДНР/ЛНР, Запорожскую и Херсонскую области, прифронтовые территории", true, "7e7a4719-e169-5889-ab39-bc263dc13e3f"),
        Create("liability-tightening", "Ужесточение ответственности", TagAspect.Direction, "Повышает наказание, расширяет состав правонарушения, усиливает контроль", false, "c3c5b221-6654-5b9c-bcda-2f9ea4e88dcd"),
        Create("liability-relaxation", "Смягчение ответственности", TagAspect.Direction, "Снижает наказание, декриминализует, отменяет ограничение", false, "6ae195db-747b-58ab-8d6f-a0ceb8973820"),
        Create("power-redistribution", "Перераспределение полномочий", TagAspect.Direction, "Меняет компетенцию федерального центра, регионов или местного самоуправления", true, "dffc97e5-e351-53d0-85f5-7acd9a8ae383"),
    ];

    /// <summary>
    /// Находит идентификатор тега по машинному имени
    /// </summary>
    /// <param name="slug">Машинное имя тега</param>
    /// <returns>Идентификатор тега или null, если тега нет в начальном наборе</returns>
    public static Guid? FindId(string slug)
        => Entities.FirstOrDefault(x => string.Equals(x.Slug, slug, StringComparison.Ordinal))?.Id;

    private static Tag Create(string slug, string title, TagAspect aspect, string description, bool isExperimental, string id)
        => new()
        {
            Id = Guid.Parse(id),
            Slug = slug,
            Title = title,
            Aspect = aspect,
            Sentiment = null,
            Description = description,
            Status = TagStatus.Active,
            MergedIntoTagId = null,
            IsExperimental = isExperimental,
            CreatedAt = SeedTimestamp.Value,
            UpdatedAt = SeedTimestamp.Value,
            DeletedAt = null,
        };
}