using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Правила автотегирования: справочник и массовое применение
/// </summary>
public interface ITagRuleService
{
    /// <summary>
    /// Возвращает все правила (включая выключенные)
    /// </summary>
    Task<IReadOnlyCollection<TagRuleModel>> GetRules(CancellationToken cancellationToken);

    /// <summary>
    /// Создаёт правило; шаблон проверяется компиляцией
    /// </summary>
    Task<TagRuleModel> Create(CreateTagRuleModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Изменяет правило; шаблон проверяется компиляцией
    /// </summary>
    Task<TagRuleModel> Update(Guid id, UpdateTagRuleModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Применяет правила: совпадения создают pending-привязки к законопроектам (идемпотентно)
    /// </summary>
    /// <param name="model">Режим, ограничение выборки и набор правил</param>
    /// <param name="user">Автор запуска (null — CLI)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<TagRuleApplyResultModel> Apply(ApplyTagRulesModel model, CurrentUserModel? user, CancellationToken cancellationToken);
}