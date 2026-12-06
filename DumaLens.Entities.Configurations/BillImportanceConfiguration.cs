using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="BillImportance"/>
/// </summary>
/// <remarks>
/// Ключ — законопроект: активная экспертная оценка одна, пересмотр обновляет строку.
/// Индекс по оценке обслуживает фильтр <c>minExpertImportance</c> и сортировку
/// <c>importanceDesc</c> (05-architecture.md, §3.4).
/// </remarks>
public class BillImportanceConfiguration : IEntityTypeConfiguration<BillImportance>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<BillImportance> builder)
    {
        builder.ToTable("BillImportances");
        builder.HasKey(x => x.BillId);

        builder.Property(x => x.ExpertScore)
            .HasPrecision(4, 1)
            .IsRequired();
        builder.Property(x => x.ExpertJustification)
            .HasMaxLength(ImportanceValidationConstants.JustificationMaxLength)
            .IsRequired();
        builder.Property(x => x.MethodologyVersion)
            .HasMaxLength(ImportanceValidationConstants.MethodVersionMaxLength)
            .IsRequired();
        builder.Property(x => x.PublicScore)
            .HasPrecision(3, 1);
        builder.Property(x => x.FinalScore)
            .HasPrecision(3, 1);

        builder.HasOne(x => x.Bill)
            .WithMany()
            .HasForeignKey(x => x.BillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.ExpertScore, $"IX_{nameof(BillImportance)}_{nameof(BillImportance.ExpertScore)}");
    }
}