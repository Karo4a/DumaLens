using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="SavedQuery"/>
/// </summary>
public class SavedQueryConfiguration : IEntityTypeConfiguration<SavedQuery>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<SavedQuery> builder)
    {
        builder.ToTable("SavedQueries");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(WorkspaceValidationConstants.NameMaxLength)
            .IsRequired();
        builder.Property(x => x.QueryString)
            .HasMaxLength(WorkspaceValidationConstants.QueryStringMaxLength)
            .IsRequired();

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.OwnerId, $"IX_{nameof(SavedQuery)}_{nameof(SavedQuery.OwnerId)}");
        builder.HasIndex(x => new { x.OwnerId, x.Name }, $"AK_{nameof(SavedQuery)}_{nameof(SavedQuery.OwnerId)}_{nameof(SavedQuery.Name)}")
            .IsUnique()
            .HasFilter($"\"{nameof(SavedQuery.DeletedAt)}\" IS NULL");
    }
}