using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="BillLegalBranch"/>
/// </summary>
/// <remarks>
/// Суррогативный ключ нужен, потому что код может отсутствовать (старые карточки отдают только текст),
/// а колонка первичного ключа NULL быть не может. Уникальность — только по коду, когда он есть.
/// Сырая метка не уникальна: разные коды могут называться одинаково, а «(см. также …)» в названии
/// не означает вторую отрасль. Строки не удаляются физически: повторный импорт помечает прежние
/// значения <c>DeletedAt</c>, поэтому уникальный индекс фильтруется по активным строкам.
/// </remarks>
public class BillLegalBranchConfiguration : IEntityTypeConfiguration<BillLegalBranch>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<BillLegalBranch> builder)
    {
        builder.ToTable("BillLegalBranches");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code)
            .HasMaxLength(BillOfficialValidationConstants.ClassifierCodeLength);
        builder.Property(x => x.RawLabel)
            .HasMaxLength(BillOfficialValidationConstants.BranchLabelMaxLength)
            .IsRequired();
        builder.Property(x => x.TopCode)
            .HasMaxLength(BillOfficialValidationConstants.TopCodeLength);
        builder.Property(x => x.Source)
            .HasMaxLength(BillOfficialValidationConstants.SourceMaxLength)
            .IsRequired();

        builder.HasOne(x => x.Bill)
            .WithMany()
            .HasForeignKey(x => x.BillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.BillId, x.Code }, $"IX_{nameof(BillLegalBranch)}_{nameof(BillLegalBranch.BillId)}_{nameof(BillLegalBranch.Code)}")
            .IsUnique()
            .HasFilter($"\"{nameof(BillLegalBranch.Code)}\" IS NOT NULL AND \"{nameof(BillLegalBranch.DeletedAt)}\" IS NULL");
        builder.HasIndex(x => x.Code, $"IX_{nameof(BillLegalBranch)}_{nameof(BillLegalBranch.Code)}");
        builder.HasIndex(x => x.TopCode, $"IX_{nameof(BillLegalBranch)}_{nameof(BillLegalBranch.TopCode)}");
    }
}