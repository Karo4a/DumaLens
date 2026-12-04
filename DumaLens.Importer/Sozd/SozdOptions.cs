namespace DumaLens.Importer.Sozd;

/// <summary>
/// Параметры импорта официальных признаков СОЗД (Э11.0)
/// </summary>
public sealed class SozdOptions
{
    /// <summary>
    /// Базовый URL СОЗД
    /// </summary>
    public const string DefaultBaseUrl = "https://sozd.duma.gov.ru";

    /// <summary>
    /// Базовый URL карточек (для локальных фикстур в тестах)
    /// </summary>
    public string BaseUrl { get; set; } = DefaultBaseUrl;

    /// <summary>
    /// Пауза между запросами карточек, мс
    /// </summary>
    public int DelayMs { get; set; } = 500;

    /// <summary>
    /// Число параллельных загрузчиков карточек; пауза <see cref="DelayMs"/> действует на каждого
    /// </summary>
    /// <remarks>
    /// 1 — последовательный обход (по умолчанию), 0 — авто (половина ядер, не больше 4).
    /// Загрузка параллельная, запись в базу — всегда в одном потоке.
    /// </remarks>
    public int Workers { get; set; } = 1;

    /// <summary>
    /// Пропускать законопроекты, официальные признаки которых уже импортированы
    /// </summary>
    public bool Resume { get; set; }

    /// <summary>
    /// Ограничить число обрабатываемых карточек (0 — все); для пробных прогонов
    /// </summary>
    public int MaxCards { get; set; }

    /// <summary>
    /// Конкретные номера законопроектов (пусто — все законопроекты базы)
    /// </summary>
    public IReadOnlyCollection<string> Numbers { get; set; } = [];

    /// <summary>
    /// Выполнять импорт, даже если robots.txt источника запрещает обход
    /// </summary>
    /// <remarks>
    /// По умолчанию robots.txt соблюдается: СОЗД закрывает обход для всех User-agent.
    /// Флаг применяется только при наличии разрешения оператора источника.
    /// </remarks>
    public bool AllowDisallowedRobots { get; set; }
}