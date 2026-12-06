using DumaLens.Api.Client;
using System.Globalization;
using System.Text.Json;

namespace DumaLens.Web.Components.Shared;

/// <summary>
/// Текст ошибки Api для интерфейса: сообщение сервера либо человекочитаемый статус
/// </summary>
public static class ApiErrorText
{
    /// <summary>
    /// Описывает ошибку NSwag-клиента по статусу и телу ответа
    /// </summary>
    /// <param name="exception">Ошибка клиента</param>
    /// <param name="unauthorizedFallback">Текст для 401, если сервер не прислал сообщение</param>
    public static string Describe(ApiException exception, string? unauthorizedFallback = null)
    {
        var message = TryReadMessage(exception.Response);
        return exception.StatusCode switch
        {
            401 => message ?? unauthorizedFallback ?? "Сессия истекла. Войдите снова.",
            403 => message ?? "Недостаточно прав для этого действия",
            429 => TooManyRequests(exception, message),
            _ => message ?? $"Ошибка API ({exception.StatusCode})",
        };
    }

    /// <summary>
    /// Сообщение из тела ошибки: массив или словарь ошибок, message/detail/title
    /// </summary>
    private static string? TryReadMessage(string? response)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            return null;
        }
        try
        {
            using var document = JsonDocument.Parse(response);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }
            if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
            {
                return message.GetString();
            }
            if (root.TryGetProperty("errors", out var errors))
            {
                var joined = ReadErrors(errors);
                if (!string.IsNullOrEmpty(joined))
                {
                    return joined;
                }
            }
            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString();
            }
            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString();
            }
        }
        catch (JsonException)
        {
            // Тело ответа не JSON — используем статус
        }
        return null;
    }

    /// <summary>
    /// Объединяет сообщения из массива [{field, message}] или словаря {field: [message]}
    /// </summary>
    private static string ReadErrors(JsonElement errors)
    {
        var texts = new List<string>();
        if (errors.ValueKind == JsonValueKind.Array)
        {
            foreach (var error in errors.EnumerateArray())
            {
                if (error.ValueKind == JsonValueKind.String)
                {
                    texts.Add(error.GetString()!);
                }
                else if (error.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                {
                    texts.Add(message.GetString()!);
                }
            }
        }
        else if (errors.ValueKind == JsonValueKind.Object)
        {
            foreach (var field in errors.EnumerateObject())
            {
                if (field.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in field.Value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String))
                    {
                        texts.Add(item.GetString()!);
                    }
                }
                else if (field.Value.ValueKind == JsonValueKind.String)
                {
                    texts.Add(field.Value.GetString()!);
                }
            }
        }
        return string.Join("; ", texts.Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    /// <summary>
    /// Раскладывает ошибки валидации 422 по полям формы; сообщения без поля возвращает текстом для общего баннера.
    /// Понимает и типизированную ошибку, и обычную ApiException: тело ответа разбирается напрямую.
    /// </summary>
    /// <param name="exception">Ошибка клиента</param>
    /// <param name="fieldErrors">Словарь «поле → сообщение», заполняется заново</param>
    public static string? ApplyValidationErrors(ApiException exception, IDictionary<string, string> fieldErrors)
    {
        fieldErrors.Clear();
        var parsed = ReadValidationErrors(exception.Response);
        if (parsed.Count == 0)
        {
            return Describe(exception);
        }

        var free = new List<string>();
        foreach (var (field, message) in parsed)
        {
            if (string.IsNullOrWhiteSpace(field))
            {
                free.Add(message);
            }
            else
            {
                fieldErrors[field] = message;
            }
        }

        return free.Count > 0 ? string.Join("; ", free) : null;
    }

    /// <summary>
    /// Ошибки валидации из тела ответа: пары «поле — сообщение»
    /// </summary>
    private static List<(string? Field, string Message)> ReadValidationErrors(string? response)
    {
        var result = new List<(string? Field, string Message)>();
        if (string.IsNullOrWhiteSpace(response))
        {
            return result;
        }

        try
        {
            using var document = JsonDocument.Parse(response);
            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("errors", out var errors))
            {
                return result;
            }

            if (errors.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in errors.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        result.Add((null, item.GetString()!));
                        continue;
                    }

                    var message = item.TryGetProperty("message", out var value) && value.ValueKind == JsonValueKind.String
                        ? value.GetString()
                        : null;
                    var field = item.TryGetProperty("field", out var fieldValue) && fieldValue.ValueKind == JsonValueKind.String
                        ? fieldValue.GetString()
                        : null;
                    if (!string.IsNullOrWhiteSpace(message))
                    {
                        result.Add((field, message));
                    }
                }
            }
            else if (errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    if (field.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in field.Value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String))
                        {
                            result.Add((field.Name, item.GetString()!));
                        }
                    }
                    else if (field.Value.ValueKind == JsonValueKind.String)
                    {
                        result.Add((field.Name, field.Value.GetString()!));
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Тело не JSON — ошибка покажется общим текстом
        }

        return result;
    }

    /// <summary>
    /// Текст 429 с ожиданием из заголовка Retry-After (если сервер его прислал)
    /// </summary>
    private static string TooManyRequests(ApiException exception, string? message)
    {
        var header = exception.Headers?
            .FirstOrDefault(pair => string.Equals(pair.Key, "Retry-After", StringComparison.OrdinalIgnoreCase));
        var raw = header?.Value?.FirstOrDefault();
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) && seconds > 0)
        {
            return $"Слишком много запросов. Повторите через {seconds} с";
        }
        return message ?? "Слишком много запросов. Повторите позже";
    }
}