using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskDueReminderConfiguration
    : IEntityTypeConfiguration<TaskDueReminder>
{
    public void Configure(EntityTypeBuilder<TaskDueReminder> builder)
    {
        builder.ToTable("TaskDueReminders");

        builder.HasKey(reminder => new
        {
            reminder.TaskId,
            reminder.UserId,
            reminder.DueDate,
            reminder.Kind
        });

        builder.Property(reminder => reminder.Kind)
            .HasConversion<int>();

        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(reminder => reminder.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(reminder => reminder.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
