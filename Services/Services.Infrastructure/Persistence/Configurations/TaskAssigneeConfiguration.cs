using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskAssigneeConfiguration
    : IEntityTypeConfiguration<TaskAssignee>
{
    public void Configure(EntityTypeBuilder<TaskAssignee> builder)
    {
        builder.ToTable("TaskAssignees");

        builder.HasKey(assignee => new
        {
            assignee.TaskId,
            assignee.UserId
        });

        builder.Property(assignee => assignee.AssignedAt)
            .IsRequired();

        builder.HasIndex(assignee => assignee.UserId);

        builder.HasOne<TaskItem>()
            .WithMany(task => task.Assignees)
            .HasForeignKey(assignee => assignee.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(assignee => assignee.User)
            .WithMany()
            .HasForeignKey(assignee => assignee.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
