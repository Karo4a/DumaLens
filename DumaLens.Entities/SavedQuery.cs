using DumaLens.Entities.Contracts;

namespace DumaLens.Entities;

/// <summary>
/// Сохранённый поисковый запрос исследователя
/// </summary>
/// <remarks>
/// Личный объект владельца: публичного каталога нет, доступ проверяется по <see cref="OwnerId"/>.
/// Хранится каноническая строка запроса (часть URL /search после «?») — восстановление открывает
/// тот же поиск без повторного ввода фильтров.
/// </remarks>
public class SavedQuery : DbBaseEntity
{
    /// <summary>
    /// Владелец запроса
    /// </summary>
    public Guid OwnerId { get; set; }

    /// <summary>
    /// Название запроса
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Каноническая строка запроса (часть URL поиска после «?»)
    /// </summary>
    public string QueryString { get; set; } = string.Empty;

    /// <summary>
    /// Владелец
    /// </summary>
    public User Owner { get; set; } = null!;
}