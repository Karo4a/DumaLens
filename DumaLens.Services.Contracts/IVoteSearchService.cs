using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Сервис поиска голосований
/// </summary>
public interface IVoteSearchService
{
    /// <summary>
    /// Ищет голосования по запросу: валидация параметров, разрешение ссылок, поиск, маппинг в модель сервиса
    /// </summary>
    /// <param name="query">Запрос поиска</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Страница выдачи с общим числом совпадений</returns>
    /// <exception cref="Exceptions.DumaLensValidationException">
    /// Некорректные параметры запроса (пороги, стадии, пагинация, даты, число условий) или неизвестная фракция
    /// </exception>
    /// <remarks>
    /// Неизвестный номер законопроекта или созыва даёт пустую выдачу (фильтр без совпадений), а не ошибку.
    /// </remarks>
    Task<VoteSearchResultModel> Search(VoteSearchQueryModel query, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает всю выборку поиска для экспорта (без пагинации, не более maxRows строк)
    /// </summary>
    /// <param name="query">Запрос поиска (пагинация игнорируется)</param>
    /// <param name="maxRows">Лимит строк экспорта</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <exception cref="Exceptions.DumaLensValidationException">Выборка больше лимита строк — нужно сузить фильтр</exception>
    Task<VoteSearchExportModel> Export(VoteSearchQueryModel query, int maxRows, CancellationToken cancellationToken);
}