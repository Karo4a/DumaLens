using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="CollectionItem"/>
/// </summary>
public class CollectionItemConfiguration : IEntityTypeConfiguration<CollectionItem>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<CollectionItem> builder)
    {
        builder.ToTable("CollectionItems");
        builder.HasKey(x => new { x.CollectionId, x.ItemType, x.ItemKey });

        builder.Property(x => x.ItemType)
            .HasConversion<string>()
            .HasMaxLength(WorkspaceValidationConstants.ItemTypeMaxLength)
            .IsRequired();
        builder.Property(x => x.ItemKey)
            .HasMaxLength(WorkspaceValidationConstants.ItemKeyMaxLength)
            .IsRequired();

        builder.HasOne(x => x.Collection)
            .WithMany()
            .HasForeignKey(x => x.CollectionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}