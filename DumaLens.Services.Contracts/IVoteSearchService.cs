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
    /// Проверяет лимит строк экспорта и возвращает размер выборки
    /// </summary>
    /// <param name="query">Запрос поиска (пагинация игнорируется)</param>
    /// <param name="maxRows">Лимит строк экспорта</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Число строк выборки (0 — фильтр без совпадений)</returns>
    /// <exception cref="Exceptions.DumaLensValidationException">Выборка больше лимита строк — нужно сузить фильтр</exception>
    Task<int> ExportCount(VoteSearchQueryModel query, int maxRows, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает порцию выборки для потокового экспорта: память не зависит от числа строк
    /// </summary>
    /// <param name="plan">План экспорта: запрос уже проверен, общее число строк известно</param>
    /// <param name="pageNumber">Номер порции (с 1) в порядке сортировки запроса</param>
    /// <param name="pageSize">Размер порции</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Строки выборки с тегами; пустая коллекция — порция за пределами выдачи</returns>
    /// <remarks>
    /// Порции читаются отдельными запросами: выдача, меняющаяся между ними (импорт), может дать
    /// сдвиг строк — для экспорта это допустимо. Подсчёт общего числа строк и сводка по разделам
    /// отрасли в порционных запросах не выполняются.
    /// </remarks>
    Task<IReadOnlyCollection<VoteSearchItemModel>> ExportChunk(VoteSearchExportPlanModel plan, int pageNumber, int pageSize, CancellationToken cancellationToken);
}