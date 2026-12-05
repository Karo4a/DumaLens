using DumaLens.Entities;
using DumaLens.Entities.Default;
using DumaLens.Entities.ValidationConstants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DumaLens.Entities.Configurations;

/// <summary>
/// Описывает конфигурацию <see cref="Tag"/>
/// </summary>
/// <remarks>
/// Справочник редакционных тегов: машинное имя уникально среди неудалённых строк,
/// аспект и статус хранятся строковыми токенами (контракт API совпадает с БД).
/// Стартовый набор из 15 тегов применяется HasData; идентификаторы фиксированы.
/// </remarks>
public class TagConfiguration : IEntityTypeConfiguration<Tag>, IEntityConfiguration
{
    /// <inheritdoc cref="IEntityTypeConfiguration{TEntity}.Configure"/>
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("Tags");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Slug)
            .HasMaxLength(TagValidationConstants.SlugMaxLength)
            .IsRequired();
        builder.Property(x => x.Title)
            .HasMaxLength(TagValidationConstants.TitleMaxLength)
            .IsRequired();
        builder.Property(x => x.Aspect)
            .HasConversion<string>()
            .HasMaxLength(TagValidationConstants.TokenMaxLength);
        builder.Property(x => x.Sentiment)
            .HasMaxLength(TagValidationConstants.SentimentMaxLength);
        builder.Property(x => x.Description)
            .HasMaxLength(TagValidationConstants.DescriptionMaxLength);
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(TagValidationConstants.TokenMaxLength);

        builder.HasIndex(x => x.Slug, $"IX_{nameof(Tag)}_{nameof(Tag.Slug)}")
            .IsUnique()
            .HasFilter($"\"{nameof(Tag.DeletedAt)}\" IS NULL");
        builder.HasIndex(x => x.Aspect, $"IX_{nameof(Tag)}_{nameof(Tag.Aspect)}");
        builder.HasIndex(x => x.Status, $"IX_{nameof(Tag)}_{nameof(Tag.Status)}");

        builder.HasData(TagsDefault.Entities);
    }
}