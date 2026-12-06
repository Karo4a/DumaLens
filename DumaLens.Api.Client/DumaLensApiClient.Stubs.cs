using System.Text;

namespace DumaLens.Api.Client;

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента AuthClient
/// </summary>
public partial class AuthClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента BillsClient
/// </summary>
public partial class BillsClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента ConvocationsClient
/// </summary>
public partial class ConvocationsClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента DeputiesClient
/// </summary>
public partial class DeputiesClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента FactionsClient
/// </summary>
public partial class FactionsClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента StatsClient
/// </summary>
public partial class StatsClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента UsersClient
/// </summary>
public partial class UsersClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента ClassifiersClient
/// </summary>
public partial class ClassifiersClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента VotesClient
/// </summary>
public partial class VotesClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}
/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента TagsClient
/// </summary>
public partial class TagsClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента ModerationClient
/// </summary>
public partial class ModerationClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента AuditClient
/// </summary>
public partial class AuditClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}

/// <summary>
/// Заглушки для методов PrepareRequestAsync и ProcessResponseAsync клиента MeClient
/// </summary>
public partial class MeClient
{
    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с финальным URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, string url, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается перед отправкой HTTP-запроса (с построителем URL)
    /// </summary>
    protected virtual Task PrepareRequestAsync(HttpClient client, HttpRequestMessage request, StringBuilder urlBuilder, CancellationToken cancellationToken)
        => Task.CompletedTask;

    /// <summary>
    /// Вызывается после получения HTTP-ответа
    /// </summary>
    protected virtual Task ProcessResponseAsync(HttpClient client, HttpResponseMessage response, CancellationToken cancellationToken)
        => Task.CompletedTask;
}