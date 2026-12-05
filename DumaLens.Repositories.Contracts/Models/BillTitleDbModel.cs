namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Заголовок голосования законопроекта — вход автоприменения правил
/// </summary>
public class BillTitleDbModel
{
    /// <summary>
    /// Идентификатор законопроекта
    /// </summary>
    public Guid BillId { get; set; }

    /// <summary>
    /// Заголовок голосования (нормализованный)
    /// </summary>
    public string Title { get; set; } = string.Empty;
}