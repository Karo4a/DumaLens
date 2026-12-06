using DumaLens.Entities.Default;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="LegalBranchLabelAlias"/>
/// </summary>
/// <remarks>
/// Ключ — сама текстовая метка: одинаковых меток у разных рубрик быть не может, а хранить
/// нормализованную копию незачем — сравнение при разрешении метки идёт по нормализованному виду обеих сторон.
/// Ссылка на рубрику справочника обязательна: метка без кода классификатора не имеет смысла.
/// </remarks>
public class LegalBranchLabelAliasConfiguration : IEntityTypeConfiguration<LegalBranchLabelAlias>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<LegalBranchLabelAlias> builder)
    {
        builder.ToTable("LegalBranchLabelAliases");
        builder.HasKey(x => x.Label);

        builder.Property(x => x.Label)
            .HasMaxLength(BillOfficialValidationConstants.BranchLabelMaxLength)
            .IsRequired();
        builder.Property(x => x.Code)
            .HasMaxLength(BillOfficialValidationConstants.ClassifierCodeLength)
            .IsRequired();
        builder.Property(x => x.Source)
            .HasMaxLength(BillOfficialValidationConstants.SourceMaxLength)
            .IsRequired();

        builder.HasOne<ClassifierCode>()
            .WithMany()
            .HasForeignKey(x => x.Code)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Code, "IX_LegalBranchLabelAlias_Code");

        builder.HasData(LegalBranchLabelAliasesDefault.Create());
    }
}