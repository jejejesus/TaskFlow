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

        builder.HasKey(change => new
        {
            change.EntryId,
            change.Field
        });

        builder.Property(change => change.Field)
            .HasConversion<int>();
    }
}
