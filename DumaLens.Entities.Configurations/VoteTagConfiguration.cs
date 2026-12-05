using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="VoteTag"/>
/// </summary>
/// <remarks>
/// Привязки к голосованиям без законопроекта: ключ (голосование, тег), строки не удаляются
/// физически. Индекс (<c>TagId</c>, <c>Status</c>) обслуживает очередь и счётчики тега.
/// </remarks>
public class VoteTagConfiguration : IEntityTypeConfiguration<VoteTag>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<VoteTag> builder)
    {
        builder.ToTable("VoteTags");
        builder.HasKey(x => new { x.VoteId, x.TagId });

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(TagValidationConstants.TokenMaxLength);
        builder.Property(x => x.Source)
            .HasConversion<string>()
            .HasMaxLength(TagValidationConstants.TokenMaxLength);
        builder.Property(x => x.Justification)
            .HasMaxLength(TagValidationConstants.JustificationMaxLength);
        builder.Property(x => x.MethodVersion)
            .HasMaxLength(TagValidationConstants.MethodVersionMaxLength);

        builder.HasOne(x => x.Vote)
            .WithMany()
            .HasForeignKey(x => x.VoteId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Tag)
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.TagId, x.Status }, $"IX_{nameof(VoteTag)}_{nameof(VoteTag.TagId)}_{nameof(VoteTag.Status)}");
    }
}