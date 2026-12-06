using DumaLens.Entities;
using DumaLens.Parsing.Contracts.Models;

namespace DumaLens.Importer.Sozd;

/// <summary>
/// Определение кода отрасли по официальному названию раздела классификатора правовых актов
/// </summary>
/// <remarks>
/// Старые карточки СОЗД отдают отрасль только текстом: кода в источнике нет. Метки дословно совпадают
/// либо с названием раздела верхнего уровня действующего классификатора (например, «Финансы» и 080.000.000),
/// либо с разделом Общеправового классификатора 1993 года — такие случаи закрывает справочник соответствий
/// (<see cref="LegalBranchLabelAlias"/>), собранный по официальной таблице соответствия. Код подставляется
/// только по одному из двух источников; всё остальное остаётся текстовой меткой, потому что угадывать код
/// нельзя (06-implementation-plan.md, риск «старые карточки СОЗД»).
/// </remarks>
public static class LegalBranchCodeResolver
{
    /// <summary>
    /// Строит индекс «название раздела верхнего уровня → код», дополняя его соответствиями текстовых меток
    /// </summary>
    /// <param name="codes">Коды классификатора правовых актов</param>
    /// <param name="aliases">Соответствия текстовых меток старых карточек рубрикам классификатора</param>
    /// <remarks>
    /// Учитываются только разделы верхнего уровня: подразделы и листья по метке не сопоставляются,
    /// иначе короткая старая метка может совпасть с названием третьего уровня и подменить отрасль.
    /// Соответствия из таблицы классификатора важнее совпадения по названию раздела: таблица — утверждённый
    /// документ, а совпадение названий у разных схем даёт лишь похожие слова.
    /// </remarks>
    public static Dictionary<string, string> BuildIndex(
        IEnumerable<ClassifierCode> codes,
        IEnumerable<LegalBranchLabelAlias>? aliases = null)
    {
        var index = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var alias in aliases ?? [])
        {
            var label = Normalize(alias.Label);
            if (label.Length > 0)
            {
                index[label] = alias.Code;
            }
        }
        foreach (var code in codes.Where(code => code.Level == 1))
        {
            var name = Normalize(code.Name);
            if (name.Length > 0)
            {
                index.TryAdd(name, code.Code);
            }
        }
        return index;
    }

    /// <summary>
    /// Определяет код по названию раздела; false — совпадения нет и метка остаётся текстовой
    /// </summary>
    /// <param name="rawLabel">Название отрасли как в карточке</param>
    /// <param name="index">Индекс «название → код» (<see cref="BuildIndex"/>)</param>
    /// <param name="code">Код раздела при совпадении</param>
    public static bool TryResolve(string rawLabel, IReadOnlyDictionary<string, string> index, out string code)
    {
        if (index.TryGetValue(Normalize(rawLabel), out var found))
        {
            code = found;
            return true;
        }
        code = string.Empty;
        return false;
    }

    /// <summary>
    /// Дополняет строки отрасли кодом по названию раздела и убирает строки с повторяющимся кодом
    /// </summary>
    /// <param name="branches">Разобранные строки отрасли карточки</param>
    /// <param name="index">Индекс «название → код» (<see cref="BuildIndex"/>)</param>
    /// <param name="resolved">Число строк, которым код определён по названию</param>
    /// <returns>Строки в исходном порядке, безопасные для уникального индекса (BillId, Code)</returns>
    /// <remarks>
    /// Если после определения кода две метки законопроекта совпали, вторая строка отбрасывается:
    /// иначе сохранение упадёт на IX_BillLegalBranch_BillId_Code.
    /// </remarks>
    public static IReadOnlyList<ParsedLegalBranch> Apply(
        IReadOnlyCollection<ParsedLegalBranch> branches,
        IReadOnlyDictionary<string, string> index,
        out int resolved)
    {
        resolved = 0;
        var result = new List<ParsedLegalBranch>(branches.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var branch in branches)
        {
            if (branch.Code == null && TryResolve(branch.RawLabel, index, out var code))
            {
                branch.Code = code;
                branch.TopCode = code[..3];
                resolved++;
            }
            if (branch.Code != null && !seen.Add(branch.Code))
            {
                continue;
            }
            result.Add(branch);
        }
        return result;
    }

    /// <summary>
    /// Нормализует метку: внешние и повторяющиеся внутренние пробелы не влияют на сравнение
    /// </summary>
    private static string Normalize(string? value)
        => string.Join(' ', (value ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}