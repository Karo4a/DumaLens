using DumaLens.Parsing.Contracts.Models;

namespace DumaLens.Parsing.Contracts;

/// <summary>
/// Парсер карточки законопроекта СОЗД (официальные признаки)
/// </summary>
public interface ISozdBillParser
{
    /// <summary>
    /// Разбирает паспортную таблицу карточки: отрасль законодательства, тематический блок,
    /// форму, ответственный и профильный комитеты, принадлежность к примерной программе
    /// </summary>
    /// <param name="html">HTML карточки законопроекта</param>
    /// <returns>Официальные признаки карточки; отсутствующие поля — null</returns>
    ParsedBillCard Parse(string html);
}