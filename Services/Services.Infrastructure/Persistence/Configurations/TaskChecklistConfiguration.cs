using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskChecklistConfiguration
    : IEntityTypeConfiguration<TaskChecklist>
{
    public void Configure(EntityTypeBuilder<TaskChecklist> builder)
    {
        builder.ToTable("TaskChecklists");

        builder.HasKey(checklist => checklist.Id);

        builder.Property(checklist => checklist.Id)
            .ValueGeneratedNever();

        builder.Property(checklist => checklist.Name)
            .HasMaxLength(TaskChecklist.MaxNameLength)
            .IsRequired();

        builder.HasIndex(checklist => checklist.TaskId);

        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(checklist => checklist.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(checklist => checklist.Items)
            .WithOne()
            .HasForeignKey(item => item.ChecklistId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
