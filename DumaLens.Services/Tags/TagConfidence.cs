using DumaLens.Entities.ValidationConstants;

namespace DumaLens.Services.Tags;

/// <summary>
/// Оценка уверенности автоматической привязки по независимым признакам
/// </summary>
/// <remarks>
/// Число совпавших заголовков не является свидетельством: 2,77 заголовка на законопроект —
/// это повторные чтения одного и того же текста (1,29 различного текста), а классы шума
/// дают совпадения во всех чтениях сразу. Поэтому уверенность растёт от числа различных
/// правила тега и от попадания в фокус-часть заголовка «(в части …)». Вес правила задаёт базовый
/// уровень только того правила, к которому он относится, а не всего набора: одно правило с весом 1 —
/// 0,70; два правила — 0,90; попадание в фокус добавляет 0,15.
/// </remarks>
public static class TagConfidence
{
    /// <summary>
    /// Считает уверенность привязки
    /// </summary>
    /// <param name="ruleWeights">Веса различных сработавших правил тега</param>
    /// <param name="isFocus">Хотя бы одно совпадение в фокус-части заголовка</param>
    /// <returns>Уверенность от 0 до 1 с шагом 0,01</returns>
    public static decimal Compute(IReadOnlyCollection<decimal> ruleWeights, bool isFocus)
    {
        if (ruleWeights.Count == 0)
        {
            return 0m;
        }

        // База масштабируется весом лучшего правила; прибавки за независимые подтверждения
        // и фокус-часть от веса не зависят, иначе шкала тега сжимается по его же худшему правилу
        var value = TagValidationConstants.BindingConfidenceBase * ruleWeights.Max()
            + (ruleWeights.Count - 1) * TagValidationConstants.BindingConfidencePerRule
            + (isFocus ? TagValidationConstants.BindingConfidenceFocus : 0m);
        return Math.Min(1m, Math.Round(value, 2, MidpointRounding.AwayFromZero));
    }
}