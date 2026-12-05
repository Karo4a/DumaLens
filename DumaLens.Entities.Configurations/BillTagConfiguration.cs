using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="BillTag"/>
/// </summary>
/// <remarks>
/// Составной ключ (законопроект, тег) — привязка является фактом разметки;
/// строки не удаляются физически, статус меняется. Индекс (<c>TagId</c>, <c>Status</c>)
/// обслуживает обратный поиск: очередь модерации и счётчики тега.
/// </remarks>
public class BillTagConfiguration : IEntityTypeConfiguration<BillTag>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<BillTag> builder)
    {
        builder.ToTable("BillTags");
        builder.HasKey(x => new { x.BillId, x.TagId });

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(TagValidationConstants.TokenMaxLength);
        builder.Property(x => x.Source)
            .HasConversion<string>()
            .HasMaxLength(TagValidationConstants.TokenMaxLength);
        builder.Property(x => x.Justification)
            .HasMaxLength(TagValidationConstants.JustificationMaxLength);
        builder.Property(x => x.Confidence)
            .HasPrecision(3, 2);
        builder.Property(x => x.EvidenceCount);
        builder.Property(x => x.MethodVersion)
            .HasMaxLength(TagValidationConstants.MethodVersionMaxLength);

        builder.HasOne(x => x.Bill)
            .WithMany()
            .HasForeignKey(x => x.BillId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Tag)
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TagId, x.Status }, $"IX_{nameof(BillTag)}_{nameof(BillTag.TagId)}_{nameof(BillTag.Status)}");
    }
}