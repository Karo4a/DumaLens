using DumaLens.Entities;
using DumaLens.Entities.Default;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="TagRule"/>
/// </summary>
/// <remarks>
/// Правила начального набора применяются HasData: 66 шаблонов — 50 для 12 тегов
/// и 16 для трёх экспериментальных (их привязки всегда pending).
/// </remarks>
public class TagRuleConfiguration : IEntityTypeConfiguration<TagRule>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<TagRule> builder)
    {
        builder.ToTable("TagRules");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Pattern)
            .HasMaxLength(TagValidationConstants.PatternMaxLength)
            .IsRequired();
        builder.Property(x => x.ExcludePattern)
            .HasMaxLength(TagValidationConstants.PatternMaxLength);
        builder.Property(x => x.ContextStems)
            .HasColumnType("text[]");
        builder.Property(x => x.ContextWindow);
        builder.Property(x => x.Weight)
            .HasPrecision(3, 2)
            .HasDefaultValue(TagValidationConstants.RuleWeightDefault);
        builder.Property(x => x.Field)
            .HasMaxLength(TagValidationConstants.FieldMaxLength)
            .IsRequired();
        builder.Property(x => x.MethodVersion)
            .HasMaxLength(TagValidationConstants.MethodVersionMaxLength)
            .IsRequired();

        builder.HasOne(x => x.Tag)
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TagId, $"IX_{nameof(TagRule)}_{nameof(TagRule.TagId)}");
        builder.HasIndex(x => x.Enabled, $"IX_{nameof(TagRule)}_{nameof(TagRule.Enabled)}");

        builder.HasData(TagRulesDefault.Entities);
    }
}