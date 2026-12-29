using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskHistoryEntryConfiguration
    : IEntityTypeConfiguration<TaskHistoryEntry>
{
    public void Configure(EntityTypeBuilder<TaskHistoryEntry> builder)
    {
        builder.ToTable("TaskHistory");

        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.Id)
            .ValueGeneratedNever();

        builder.HasIndex(entry => new
        {
            entry.TaskId,
            entry.CreatedAt,
            entry.Id
        });

        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(entry => entry.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(entry => entry.User)
            .WithMany()
            .HasForeignKey(entry => entry.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(entry => entry.Changes)
            .WithOne()
            .HasForeignKey(change => change.EntryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
