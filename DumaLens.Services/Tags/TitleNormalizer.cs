using System.Text.RegularExpressions;

namespace DumaLens.Services.Tags;

/// <summary>
/// Нормализация заголовка голосования перед применением правил автотегирования
/// </summary>
/// <remarks>
/// Заголовки голосований содержат технические пометки: префикс чтения и таблицы поправок
/// («(2 чтение таб. 2 цифровые поправки, поправка № 114)»), а также хвост
/// «(принят в 1 чтении с наименованием …)» с устаревшим названием. Без отсечения этих
/// частей правила ловят слова из служебного текста: «цифровые поправки» дают ложное
/// попадание в `digital-data` (482 заголовка полного массива).
/// <para>
/// Отдельно распознаются процедурные акты — кадровые и организационные постановления
/// (состав комитетов, назначение министров, планы «правительственного часа», заявления,
/// согласительные комиссии). Они не меняют регулирование и исключаются до сопоставления
/// для всех тегов: 2 020 заголовков (3,0% массива).
/// </para>
/// </remarks>
public static class TitleNormalizer
{
    private static readonly Regex ProjectMarker = new(
        @"О проекте|ФЗ №",
        RegexOptions.CultureInvariant | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(250));

    private static readonly Regex AdoptedTail = new(
        @"\((?:принят[а-яё]*)\s+в\s+1\s+чтении.*$",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(250));

    private static readonly Regex Procedural = new(
        @"Комитет[а-яё]*\s+Государственной\s+Думы|заместител[а-яё]*\s+председател|О\s+составе|О\s+первом\s+заместителе"
        + @"|правительственного\s+часа|О\s+плане\s+проведения|досрочном\s+прекращении\s+полномочий"
        + @"|согласительной\s+комиссии|О\s+заявлении\s+Государственной\s+Думы|Об\s+обращении\s+Государственной\s+Думы"
        + @"|Об\s+информации\s+(?:Министра|Заместителя|Председателя)|Об\s+избрании|Министром\s|О\s+назначении"
        + @"|О\s+досрочном|О\s+внесении\s+изменени[а-яё]*\s+в\s+постановлени[а-яё]*\s+Государственной\s+Думы",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
        TimeSpan.FromMilliseconds(250));

    /// <summary>
    /// Нормализует заголовок: отсекает технический префикс и хвост о принятии в первом чтении
    /// </summary>
    /// <param name="title">Исходный заголовок голосования</param>
    /// <returns>Заголовок без служебных частей</returns>
    public static string Normalize(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return string.Empty;
        }

        var marker = ProjectMarker.Match(title);
        var text = marker.Success ? title[marker.Index..] : title;
        text = AdoptedTail.Replace(text, string.Empty);
        return text.Trim();
    }

    /// <summary>
    /// Процедурный акт: кадровое или организационное постановление, которое не меняет регулирование
    /// </summary>
    /// <param name="title">Заголовок голосования</param>
    /// <returns>true — заголовок исключается из сопоставления</returns>
    public static bool IsProcedural(string title)
        => !string.IsNullOrWhiteSpace(title) && Procedural.IsMatch(title);
}