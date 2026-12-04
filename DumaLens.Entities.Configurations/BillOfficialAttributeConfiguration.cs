using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="BillOfficialAttribute"/>
/// </summary>
/// <remarks>
/// Комитеты и примерная программа хранятся строкой целиком: запятые внутри названий
/// не разделяют значения (18-initial-tags.md, §5.1).
/// </remarks>
public class BillOfficialAttributeConfiguration : IEntityTypeConfiguration<BillOfficialAttribute>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<BillOfficialAttribute> builder)
    {
        builder.ToTable("BillOfficialAttributes");
        builder.HasKey(x => x.BillId);

        builder.Property(x => x.Form)
            .HasMaxLength(BillOfficialValidationConstants.FormMaxLength);
        builder.Property(x => x.ResponsibleCommittee)
            .HasMaxLength(BillOfficialValidationConstants.CommitteeMaxLength);
        builder.Property(x => x.ProfileCommittee)
            .HasMaxLength(BillOfficialValidationConstants.CommitteeMaxLength);
        builder.Property(x => x.ProgramMembership)
            .HasMaxLength(BillOfficialValidationConstants.ProgramMembershipMaxLength);
        builder.Property(x => x.Source)
            .HasMaxLength(BillOfficialValidationConstants.SourceMaxLength)
            .IsRequired();

        builder.HasOne(x => x.Bill)
            .WithMany()
            .HasForeignKey(x => x.BillId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}