using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="BillThematicBlock"/>
/// </summary>
/// <remarks>
/// Один законопроект — не более одного тематического блока; строки нет, если карточка поле не заполнила.
/// </remarks>
public class BillThematicBlockConfiguration : IEntityTypeConfiguration<BillThematicBlock>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<BillThematicBlock> builder)
    {
        builder.ToTable("BillThematicBlocks");
        builder.HasKey(x => x.BillId);

        builder.Property(x => x.TopicName)
            .HasMaxLength(BillOfficialValidationConstants.TopicNameMaxLength)
            .IsRequired();
        builder.Property(x => x.Source)
            .HasMaxLength(BillOfficialValidationConstants.SourceMaxLength)
            .IsRequired();

        builder.HasOne(x => x.Bill)
            .WithMany()
            .HasForeignKey(x => x.BillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TopicId, $"IX_{nameof(BillThematicBlock)}_{nameof(BillThematicBlock.TopicId)}");
    }
}