using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Services.Workspace;

/// <summary>
/// Строковые токены типов элементов личной коллекции в контракте API
/// </summary>
public static class CollectionTokens
{
    /// <summary>
    /// Токен элемента «голосование»
    /// </summary>
    public const string Vote = "vote";

    /// <summary>
    /// Токен элемента «законопроект»
    /// </summary>
    public const string Bill = "bill";


    /// <summary>
    /// Разбирает токен типа элемента (регистронезависимо); null — неизвестный токен
    /// </summary>
    public static CollectionItemType? Parse(string? token)
        => token?.Trim().ToLowerInvariant() switch
        {
            Vote => CollectionItemType.Vote,
            Bill => CollectionItemType.Bill,
            _ => null,
        };
}