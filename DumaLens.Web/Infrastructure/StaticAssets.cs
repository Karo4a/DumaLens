using Microsoft.AspNetCore.Hosting;
using System.Security.Cryptography;
using System.Text;

namespace DumaLens.Web.Infrastructure;

/// <summary>
/// Метка версии для собственных статических файлов Web (app.css, theme.js, ui.js)
/// </summary>
/// <remarks>
/// Эти файлы подключаются по фиксированным именам, поэтому браузер может держать их старую копию:
/// после выкатки в открытой вкладке остаётся прежний <c>ui.js</c>, а новый серверный код вызывает
/// функцию, которой в нём ещё нет. JS-интероп падает («не удалось начать скачивание»), и запроса
/// файла в логах прокси при этом нет. Метка в query меняет адрес ассета, поэтому после перезагрузки
/// страницы браузер забирает согласованный комплект.
/// Метка считается по SHA-256 содержимого, а не по времени изменения: пересборка образа с теми же
/// файлами адрес не меняет (лишних загрузок нет), а любая правка содержимого меняет его всегда.
/// </remarks>
public sealed class StaticAssets
{
    private static readonly string[] Names = ["app.css", "theme.js", "ui.js", "DumaLens.Web.styles.css"];

    /// <summary>
    /// Конструктор: метка считается один раз при старте процесса
    /// </summary>
    /// <param name="environment">Окружение хоста (каталог wwwroot)</param>
    public StaticAssets(IWebHostEnvironment environment)
    {
        Version = ComputeVersion(environment.WebRootPath);
    }

    /// <summary>
    /// Версия собственных статических файлов
    /// </summary>
    public string Version { get; }

    /// <summary>
    /// Считает метку по содержимому файлов wwwroot: имя и байты каждого файла идут в общий SHA-256
    /// </summary>
    /// <param name="webRoot">Каталог статических файлов приложения</param>
    /// <returns>Первые 16 шестнадцатеричных знаков хеша; для отсутствующих файлов — версия сборки</returns>
    private static string ComputeVersion(string? webRoot)
    {
        if (string.IsNullOrEmpty(webRoot))
        {
            return Fallback();
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var found = false;
        foreach (var name in Names)
        {
            byte[] content;
            try
            {
                var path = Path.Combine(webRoot, name);
                if (!File.Exists(path))
                {
                    continue;
                }

                content = File.ReadAllBytes(path);
            }
            catch (IOException)
            {
                // Файла нет или каталог недоступен: метка считается по остальным
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                // То же: метка считается по остальным
                continue;
            }

            hash.AppendData(Encoding.UTF8.GetBytes(name));
            hash.AppendData(content);
            hash.AppendData([0]);
            found = true;
        }

        return found
            ? Convert.ToHexString(hash.GetHashAndReset())[..16].ToLowerInvariant()
            : Fallback();
    }

    /// <summary>
    /// Запасная метка, если ни один файл не найден (например, при рендере компонента в тестах)
    /// </summary>
    private static string Fallback()
        => typeof(StaticAssets).Assembly.GetName().Version?.ToString() ?? "0";
}