namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Готовый файл экспорта
/// </summary>
public class ExportFileModel
{
    /// <summary>
    /// Имя файла
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// MIME-тип содержимого
    /// </summary>
    public string ContentType { get; set; } = string.Empty;

    /// <summary>
    /// Содержимое файла (UTF-8)
    /// </summary>
    public byte[] Content { get; set; } = [];
}