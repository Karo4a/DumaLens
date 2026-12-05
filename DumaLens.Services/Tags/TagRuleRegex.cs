using System.Text.RegularExpressions;

namespace DumaLens.Services.Tags;

/// <summary>
/// Компиляция правил автотегирования: границы слова, регистр и защита от перебора
/// </summary>
/// <remarks>
/// Шаблоны используют отрицательный просмотр назад `(?&lt;![а-яё])` и вперёд `(?![а-яё])`
/// для границ слова. <see cref="RegexOptions.NonBacktracking"/> для кириллических
/// character class-ов в .NET 8 нестабилен (NullReferenceException в символическом движке),
/// поэтому правило компилируется с таймаутом 250 мс: заголовок ограничен по длине,
/// а таймаут исключает катастрофический перебор. Регистр не учитывается, поэтому
/// аббревиатуры вроде «ЖКХ» находятся в любом написании.
/// </remarks>
internal static class TagRuleRegex
{
    /// <summary>
    /// Регулярное выражение с таймаутом
    /// </summary>
    internal static Regex Compile(string pattern)
        => new(
            pattern,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(250));

    /// <summary>
    /// Проверяет, что шаблон компилируется
    /// </summary>
    /// <param name="pattern">Шаблон</param>
    /// <param name="error">Сообщение об ошибке или null</param>
    internal static bool IsValid(string pattern, out string? error)
    {
        try
        {
            _ = Compile(pattern);
            error = null;
            return true;
        }
        catch (ArgumentException exception)
        {
            error = exception.Message;
            return false;
        }
        catch (NotSupportedException exception)
        {
            error = exception.Message;
            return false;
        }
    }
}