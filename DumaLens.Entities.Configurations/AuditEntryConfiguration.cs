using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="AuditEntry"/>
/// </summary>
/// <remarks>
/// Журнал только добавления записей: приложение не изменяет и не удаляет строки.
/// Индексы — под выборку истории объекта и чтение журнала по времени.
/// </remarks>
public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("AuditEntries");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Role)
            .HasMaxLength(TagValidationConstants.RoleMaxLength)
            .IsRequired();
        builder.Property(x => x.Action)
            .HasMaxLength(TagValidationConstants.ActionMaxLength)
            .IsRequired();
        builder.Property(x => x.EntityType)
            .HasMaxLength(TagValidationConstants.EntityTypeMaxLength)
            .IsRequired();
        builder.Property(x => x.EntityId)
            .HasMaxLength(TagValidationConstants.EntityIdMaxLength)
            .IsRequired();
        builder.Property(x => x.BeforeJson)
            .HasMaxLength(TagValidationConstants.SnapshotMaxLength);
        builder.Property(x => x.AfterJson)
            .HasMaxLength(TagValidationConstants.SnapshotMaxLength);
        builder.Property(x => x.Reason)
            .HasMaxLength(TagValidationConstants.ReasonMaxLength);

        builder.HasIndex(x => new { x.EntityType, x.EntityId }, $"IX_{nameof(AuditEntry)}_{nameof(AuditEntry.EntityType)}_{nameof(AuditEntry.EntityId)}");
        builder.HasIndex(x => x.CreatedAt, $"IX_{nameof(AuditEntry)}_{nameof(AuditEntry.CreatedAt)}");
    }
}