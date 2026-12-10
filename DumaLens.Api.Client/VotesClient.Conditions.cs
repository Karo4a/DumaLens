using System.Globalization;
using System.Net.Http.Headers;
using System.Text;

namespace DumaLens.Api.Client;

/// <summary>
/// Метаданные файла, полученного от эндпоинта экспорта (содержимое пишется сразу в целевой поток)
/// </summary>
public class ExportFileResult
{
    /// <summary>
    /// Имя файла из заголовка Content-Disposition (либо значение по умолчанию)
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// MIME-тип содержимого
    /// </summary>
    public string ContentType { get; set; } = string.Empty;
}

/// <summary>
/// Расширение клиента голосований: корректная передача фракционных условий
/// </summary>
public partial interface IVotesClient
{
    /// <summary>
    /// Поиск голосований с индексной сериализацией фракционных условий (FactionConditions[i].*)
    /// </summary>
    /// <param name="q">Текстовый запрос</param>
    /// <param name="convocation">Номер созыва</param>
    /// <param name="dateFrom">Начало диапазона дат</param>
    /// <param name="dateTo">Конец диапазона дат</param>
    /// <param name="billNumber">Номер законопроекта</param>
    /// <param name="stage">Стадия (токен имени члена)</param>
    /// <param name="outcome">Итог (accepted/rejected/unknown)</param>
    /// <param name="legalBranch">Код отрасли законодательства (030.000.000)</param>
    /// <param name="thematicBlock">Идентификатор тематического блока (62698–62703)</param>
    /// <param name="tags">Машинные имена редакционных тегов (повторяющийся ключ)</param>
    /// <param name="tagsMode">Режим объединения тегов: all или any</param>
    /// <param name="tagAspect">Аспект тегов: instrument, subject, direction</param>
    /// <param name="summary">Сводка по разделам отрасли (legalBranch)</param>
    /// <param name="minExpertImportance">Минимальная экспертная важность законопроекта (0–10)</param>
    /// <param name="sort">Сортировка (dateDesc/dateAsc/relevance/acceptCountDesc/importanceDesc)</param>
    /// <param name="page">Номер страницы</param>
    /// <param name="pageSize">Размер страницы</param>
    /// <param name="factionConditions">Фракционные условия (комбинируются И)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Страница результатов поиска</returns>
    Task<VoteSearchResultApiModel> SearchWithConditionsAsync(string? q, int? convocation, DateTimeOffset? dateFrom, DateTimeOffset? dateTo, string? billNumber, string? stage, string? outcome, string? legalBranch, int? thematicBlock, IEnumerable<string>? tags, string? tagsMode, string? tagAspect, string? summary, double? minExpertImportance, string? sort, int? page, int? pageSize, IEnumerable<FactionConditionRequestApiModel>? factionConditions, CancellationToken cancellationToken = default);

    /// <summary>
    /// Экспорт выборки поиска с индексной сериализацией фракционных условий: тело ответа пишется в поток
    /// </summary>
    /// <param name="q">Текстовый запрос</param>
    /// <param name="convocation">Номер созыва</param>
    /// <param name="dateFrom">Начало диапазона дат</param>
    /// <param name="dateTo">Конец диапазона дат</param>
    /// <param name="billNumber">Номер законопроекта</param>
    /// <param name="stage">Стадия</param>
    /// <param name="outcome">Итог</param>
    /// <param name="legalBranch">Код отрасли</param>
    /// <param name="thematicBlock">Идентификатор тематического блока</param>
    /// <param name="tags">Машинные имена тегов</param>
    /// <param name="tagsMode">Режим объединения тегов</param>
    /// <param name="tagAspect">Аспект тегов</param>
    /// <param name="summary">Сводка по разделам отрасли</param>
    /// <param name="minExpertImportance">Минимальная экспертная важность</param>
    /// <param name="sort">Сортировка</param>
    /// <param name="factionConditions">Фракционные условия</param>
    /// <param name="format">Формат: csv или json</param>
    /// <param name="target">Поток, в который пишется содержимое файла</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Имя и MIME-тип файла</returns>
    Task<ExportFileResult> ExportWithConditionsToStreamAsync(string? q, int? convocation, DateTimeOffset? dateFrom, DateTimeOffset? dateTo, string? billNumber, string? stage, string? outcome, string? legalBranch, int? thematicBlock, IEnumerable<string>? tags, string? tagsMode, string? tagAspect, string? summary, double? minExpertImportance, string? sort, IEnumerable<FactionConditionRequestApiModel>? factionConditions, string format, Stream target, CancellationToken cancellationToken = default);
}

/// <summary>
/// Реализация поиска и экспорта с корректной индексной сериализацией фракционных условий
/// </summary>
public partial class VotesClient
{
    /// <summary>
    /// Поиск голосований: фракционные условия передаются индексными ключами FactionConditions[i].*
    /// (сгенерированный SearchAsync сериализует условия через ToString, что API не связывает)
    /// </summary>
    public async Task<VoteSearchResultApiModel> SearchWithConditionsAsync(string? q, int? convocation, DateTimeOffset? dateFrom, DateTimeOffset? dateTo, string? billNumber, string? stage, string? outcome, string? legalBranch, int? thematicBlock, IEnumerable<string>? tags, string? tagsMode, string? tagAspect, string? summary, double? minExpertImportance, string? sort, int? page, int? pageSize, IEnumerable<FactionConditionRequestApiModel>? factionConditions, CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(q, convocation, dateFrom, dateTo, billNumber, stage, outcome, legalBranch, thematicBlock, tags, tagsMode, tagAspect, summary, minExpertImportance, sort, page, pageSize, factionConditions, null);
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(url, UriKind.RelativeOrAbsolute));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        await PrepareRequestAsync(_httpClient, request, url, cancellationToken).ConfigureAwait(false);

        var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        try
        {
            await ProcessResponseAsync(_httpClient, response, cancellationToken).ConfigureAwait(false);
            var headers = CollectHeaders(response);
            var status = (int)response.StatusCode;
            if (status == 200)
            {
                var objectResponse = await ReadObjectResponseAsync<VoteSearchResultApiModel>(response, headers, cancellationToken).ConfigureAwait(false);
                return objectResponse.Object ?? throw new ApiException("Response was null which was not expected.", status, objectResponse.Text, headers, null);
            }

            if (status == 422)
            {
                var objectResponse = await ReadObjectResponseAsync<ApiValidationExceptionDetail>(response, headers, cancellationToken).ConfigureAwait(false);
                throw new ApiException<ApiValidationExceptionDetail>("Unprocessable Content", status, objectResponse.Text, headers, objectResponse.Object, null);
            }

            var responseData = response.Content == null ? null : await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            throw new ApiException("The HTTP status code of the response was not expected (" + status.ToString(CultureInfo.InvariantCulture) + ").", status, responseData, headers, null);
        }
        finally
        {
            response.Dispose();
        }
    }

    /// <summary>
    /// Экспорт выборки поиска: те же фильтры и индексная сериализация фракционных условий
    /// </summary>
    /// <remarks>
    /// Тело ответа перекладывается в поток <paramref name="target"/>: файл на 10 000 строк (десятки мегабайт)
    /// не собирается в памяти и не проходит через цепь SignalR.
    /// </remarks>
    public async Task<ExportFileResult> ExportWithConditionsToStreamAsync(string? q, int? convocation, DateTimeOffset? dateFrom, DateTimeOffset? dateTo, string? billNumber, string? stage, string? outcome, string? legalBranch, int? thematicBlock, IEnumerable<string>? tags, string? tagsMode, string? tagAspect, string? summary, double? minExpertImportance, string? sort, IEnumerable<FactionConditionRequestApiModel>? factionConditions, string format, Stream target, CancellationToken cancellationToken = default)
    {
        var url = BuildUrl(q, convocation, dateFrom, dateTo, billNumber, stage, outcome, legalBranch, thematicBlock, tags, tagsMode, tagAspect, summary, minExpertImportance, sort, null, null, factionConditions, format);
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(url, UriKind.RelativeOrAbsolute));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        await PrepareRequestAsync(_httpClient, request, url, cancellationToken).ConfigureAwait(false);

        var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        try
        {
            await ProcessResponseAsync(_httpClient, response, cancellationToken).ConfigureAwait(false);
            var headers = CollectHeaders(response);
            var status = (int)response.StatusCode;
            if (status != 200)
            {
                if (status == 422)
                {
                    var objectResponse = await ReadObjectResponseAsync<ApiValidationExceptionDetail>(response, headers, cancellationToken).ConfigureAwait(false);
                    throw new ApiException<ApiValidationExceptionDetail>("Unprocessable Content", status, objectResponse.Text, headers, objectResponse.Object, null);
                }

                var responseData = response.Content == null ? null : await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                throw new ApiException("The HTTP status code of the response was not expected (" + status.ToString(CultureInfo.InvariantCulture) + ").", status, responseData, headers, null);
            }

            if (response.Content != null)
            {
                await using var source = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
                await target.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            var contentType = response.Content?.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var fileName = response.Content?.Headers.ContentDisposition?.FileNameStar
                ?? response.Content?.Headers.ContentDisposition?.FileName?.Trim('"')
                ?? $"export.{format}";
            return new ExportFileResult
            {
                ContentType = contentType,
                FileName = fileName,
            };
        }
        finally
        {
            response.Dispose();
        }
    }

    private string BuildUrl(string? q, int? convocation, DateTimeOffset? dateFrom, DateTimeOffset? dateTo, string? billNumber, string? stage, string? outcome, string? legalBranch, int? thematicBlock, IEnumerable<string>? tags, string? tagsMode, string? tagAspect, string? summary, double? minExpertImportance, string? sort, int? page, int? pageSize, IEnumerable<FactionConditionRequestApiModel>? factionConditions, string? format)
    {
        var urlBuilder = new StringBuilder();
        if (!string.IsNullOrEmpty(_baseUrl))
        {
            urlBuilder.Append(_baseUrl);
        }

        urlBuilder.Append(format == null ? "api/Votes?" : "api/Votes/export?");
        AppendParam(urlBuilder, "Q", q);
        if (convocation.HasValue)
        {
            AppendParam(urlBuilder, "Convocation", convocation.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (dateFrom.HasValue)
        {
            AppendParam(urlBuilder, "DateFrom", dateFrom.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        if (dateTo.HasValue)
        {
            AppendParam(urlBuilder, "DateTo", dateTo.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        AppendParam(urlBuilder, "BillNumber", billNumber);
        AppendParam(urlBuilder, "Stage", stage);
        AppendParam(urlBuilder, "Outcome", outcome);
        AppendParam(urlBuilder, "LegalBranch", legalBranch);
        if (thematicBlock.HasValue)
        {
            AppendParam(urlBuilder, "ThematicBlock", thematicBlock.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (tags != null)
        {
            foreach (var tag in tags)
            {
                AppendParam(urlBuilder, "Tags", tag);
            }
        }

        AppendParam(urlBuilder, "TagsMode", tagsMode);
        AppendParam(urlBuilder, "TagAspect", tagAspect);
        AppendParam(urlBuilder, "Summary", summary);
        if (minExpertImportance.HasValue)
        {
            AppendParam(urlBuilder, "MinExpertImportance", minExpertImportance.Value.ToString(CultureInfo.InvariantCulture));
        }

        AppendParam(urlBuilder, "Sort", sort);
        if (page.HasValue)
        {
            AppendParam(urlBuilder, "Page", page.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (pageSize.HasValue)
        {
            AppendParam(urlBuilder, "PageSize", pageSize.Value.ToString(CultureInfo.InvariantCulture));
        }

        if (factionConditions != null)
        {
            var index = 0;
            foreach (var condition in factionConditions)
            {
                var prefix = "FactionConditions[" + index.ToString(CultureInfo.InvariantCulture) + "].";
                AppendParam(urlBuilder, prefix + "Faction", condition.Faction);
                AppendParam(urlBuilder, prefix + "Result", condition.Result);
                AppendParam(urlBuilder, prefix + "Operator", condition.Operator);
                AppendParam(urlBuilder, prefix + "Threshold", condition.Threshold.ToString(CultureInfo.InvariantCulture));
                AppendParam(urlBuilder, prefix + "Basis", condition.Basis);
                index++;
            }
        }

        AppendParam(urlBuilder, "Format", format);
        urlBuilder.Length--;
        return urlBuilder.ToString();
    }

    private static Dictionary<string, IEnumerable<string>> CollectHeaders(HttpResponseMessage response)
    {
        var headers = new Dictionary<string, IEnumerable<string>>();
        foreach (var header in response.Headers)
        {
            headers[header.Key] = header.Value;
        }

        if (response.Content != null)
        {
            foreach (var header in response.Content.Headers)
            {
                headers[header.Key] = header.Value;
            }
        }
        return headers;
    }

    private static void AppendParam(StringBuilder builder, string key, string? value)
    {
        if (value != null)
        {
            builder.Append(Uri.EscapeDataString(key)).Append('=').Append(Uri.EscapeDataString(value)).Append('&');
        }
    }
}