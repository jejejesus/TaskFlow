using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class CustomFieldConfiguration
    : IEntityTypeConfiguration<CustomField>
{
    public void Configure(EntityTypeBuilder<CustomField> builder)
    {
        builder.ToTable("CustomFields");

        builder.HasKey(field => field.Id);

        builder.Property(field => field.Id)
            .ValueGeneratedNever();

        builder.Property(field => field.Name)
            .HasMaxLength(CustomField.MaxNameLength)
            .IsRequired();

        builder.Property(field => field.NormalizedName)
            .HasMaxLength(CustomField.MaxNameLength)
            .IsRequired();

        builder.Property(field => field.Type)
            .HasConversion<int>();

        builder.HasIndex(field => new
        {
            field.ProjectId,
            field.NormalizedName
        }).IsUnique();

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(field => field.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(field => field.Options)
            .WithOne()
            .HasForeignKey(option => option.FieldId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
