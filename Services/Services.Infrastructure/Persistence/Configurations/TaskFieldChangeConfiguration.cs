using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskFieldChangeConfiguration
    : IEntityTypeConfiguration<TaskFieldChange>
{
    public void Configure(EntityTypeBuilder<TaskFieldChange> builder)
    {
        builder.ToTable("TaskHistoryChanges");

        // Una edición puede cambiar varios campos personalizados, así que Field se puede repetir.
        builder.HasKey(change => change.Id);

        builder.Property(change => change.Id)
            .ValueGeneratedNever();

        builder.Property(change => change.Field)
            .HasConversion<int>();

        builder.Property(change => change.CustomFieldName)
            .HasMaxLength(CustomField.MaxNameLength);

        builder.Property(change => change.CustomFieldType)
            .HasConversion<int?>();
    }
}
