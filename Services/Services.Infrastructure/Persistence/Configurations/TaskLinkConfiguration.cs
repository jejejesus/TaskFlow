using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskLinkConfiguration
    : IEntityTypeConfiguration<TaskLink>
{
    public void Configure(EntityTypeBuilder<TaskLink> builder)
    {
        builder.ToTable("TaskLinks", table => table.HasCheckConstraint(
            "CK_TaskLinks_DifferentTasks",
            "\"TaskId\" <> \"OtherTaskId\""));

        builder.HasKey(link => link.Id);

        builder.Property(link => link.Id)
            .ValueGeneratedNever();

        builder.Property(link => link.Kind)
            .HasConversion<int>();

        builder.HasIndex(link => new
            {
                link.TaskId,
                link.OtherTaskId
            })
            .IsUnique();

        builder.HasIndex(link => link.OtherTaskId);

        // No se ve mientras una de las dos tareas esté en la papelera.
        builder.HasQueryFilter(link => link.Task!.DeletedAt == null
            && link.OtherTask!.DeletedAt == null);

        builder.HasOne(link => link.Task)
            .WithMany()
            .HasForeignKey(link => link.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(link => link.OtherTask)
            .WithMany()
            .HasForeignKey(link => link.OtherTaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
