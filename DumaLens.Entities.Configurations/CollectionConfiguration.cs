using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="Collection"/>
/// </summary>
public class CollectionConfiguration : IEntityTypeConfiguration<Collection>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<Collection> builder)
    {
        builder.ToTable("Collections");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(WorkspaceValidationConstants.NameMaxLength)
            .IsRequired();
        builder.Property(x => x.Description)
            .HasMaxLength(WorkspaceValidationConstants.DescriptionMaxLength);

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.OwnerId, $"IX_{nameof(Collection)}_{nameof(Collection.OwnerId)}");
        builder.HasIndex(x => new { x.OwnerId, x.Name }, $"AK_{nameof(Collection)}_{nameof(Collection.OwnerId)}_{nameof(Collection.Name)}")
            .IsUnique()
            .HasFilter($"\"{nameof(Collection.DeletedAt)}\" IS NULL");
    }
}