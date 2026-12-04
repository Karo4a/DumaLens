using DumaLens.Entities;
using DumaLens.Entities.Default;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="ClassifierCode"/>
/// </summary>
/// <remarks>
/// Код классификатора — естественный первичный ключ; аудита и soft-delete у справочника нет.
/// Родитель ссылается строкой без внешнего ключа: у листа путь в карточке может прийти неполным,
/// и промежуточных строк в справочнике может ещё не быть.
/// </remarks>
public class ClassifierCodeConfiguration : IEntityTypeConfiguration<ClassifierCode>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<ClassifierCode> builder)
    {
        builder.ToTable("ClassifierCodes");
        builder.HasKey(x => x.Code);

        builder.Property(x => x.Code)
            .HasMaxLength(BillOfficialValidationConstants.ClassifierCodeLength)
            .IsRequired();
        builder.Property(x => x.ParentCode)
            .HasMaxLength(BillOfficialValidationConstants.ClassifierCodeLength);
        builder.Property(x => x.Name)
            .HasMaxLength(BillOfficialValidationConstants.BranchLabelMaxLength)
            .IsRequired();
        builder.Property(x => x.Source)
            .HasMaxLength(BillOfficialValidationConstants.SourceMaxLength)
            .IsRequired();
        builder.Property(x => x.Version)
            .HasMaxLength(BillOfficialValidationConstants.VersionMaxLength)
            .IsRequired();

        builder.HasIndex(x => x.ParentCode, $"IX_{nameof(ClassifierCode)}_{nameof(ClassifierCode.ParentCode)}");

        // Начальное наполнение: двадцать верхних разделов классификатора № 511 (ADR-16, 18-initial-tags.md §2.1)
        builder.HasData(ClassifierCodesDefault.Create());
    }
}