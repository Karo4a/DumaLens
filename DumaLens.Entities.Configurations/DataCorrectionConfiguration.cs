using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="DataCorrection"/>
/// </summary>
/// <remarks>
/// Исправления нормализации редакционного слоя: строки не удаляются, откат — новая запись
/// со статусом reverted. Индексы — под историю объекта и фильтр по статусу.
/// </remarks>
public class DataCorrectionConfiguration : IEntityTypeConfiguration<DataCorrection>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<DataCorrection> builder)
    {
        builder.ToTable("DataCorrections");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.EntityType)
            .HasMaxLength(TagValidationConstants.EntityTypeMaxLength)
            .IsRequired();
        builder.Property(x => x.EntityId)
            .HasMaxLength(TagValidationConstants.EntityIdMaxLength)
            .IsRequired();
        builder.Property(x => x.Field)
            .HasMaxLength(TagValidationConstants.FieldMaxLength)
            .IsRequired();
        builder.Property(x => x.OldValue)
            .HasMaxLength(TagValidationConstants.CorrectionValueMaxLength);
        builder.Property(x => x.NewValue)
            .HasMaxLength(TagValidationConstants.CorrectionValueMaxLength);
        builder.Property(x => x.Reason)
            .HasMaxLength(TagValidationConstants.ReasonMaxLength)
            .IsRequired();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(TagValidationConstants.TokenMaxLength);

        builder.HasIndex(x => new { x.EntityType, x.EntityId }, $"IX_{nameof(DataCorrection)}_{nameof(DataCorrection.EntityType)}_{nameof(DataCorrection.EntityId)}");
        builder.HasIndex(x => x.Status, $"IX_{nameof(DataCorrection)}_{nameof(DataCorrection.Status)}");
    }
}