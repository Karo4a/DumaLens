using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Публичное чтение редакционных тегов
/// </summary>
public interface ITagService
{
    /// <summary>
    /// Возвращает публичный справочник: active-теги с approved-привязками и счётчиками
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<IReadOnlyCollection<TagModel>> GetPublicTags(CancellationToken cancellationToken);
}