using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskDependencyConfiguration
    : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(EntityTypeBuilder<TaskDependency> builder)
    {
        builder.ToTable("TaskDependencies", table => table.HasCheckConstraint(
            "CK_TaskDependencies_DifferentTasks",
            "\"BlockingTaskId\" <> \"BlockedTaskId\""));

        builder.HasKey(dependency => dependency.Id);

        builder.Property(dependency => dependency.Id)
            .ValueGeneratedNever();

        builder.HasIndex(dependency => new
            {
                dependency.BlockedTaskId,
                dependency.BlockingTaskId
            })
            .IsUnique();

        builder.HasIndex(dependency => dependency.BlockingTaskId);

        builder.HasOne(dependency => dependency.BlockingTask)
            .WithMany()
            .HasForeignKey(dependency => dependency.BlockingTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(dependency => dependency.BlockedTask)
            .WithMany()
            .HasForeignKey(dependency => dependency.BlockedTaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
