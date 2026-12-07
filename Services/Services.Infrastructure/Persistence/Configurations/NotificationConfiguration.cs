using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration
    : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.Id)
            .ValueGeneratedNever();

        builder.Property(notification => notification.UserId)
            .IsRequired();

        builder.Property(notification => notification.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(notification => notification.Title)
            .HasMaxLength(Notification.MaxTitleLength)
            .IsRequired();

        builder.Property(notification => notification.Message)
            .HasMaxLength(Notification.MaxMessageLength)
            .IsRequired();

        builder.Property(notification => notification.IsRead)
            .IsRequired();

        builder.Property(notification => notification.CreatedAt)
            .IsRequired();

        builder.HasIndex(notification => new
        {
            notification.UserId,
            notification.IsRead,
            notification.CreatedAt
        });

        builder.HasIndex(notification => new
        {
            notification.UserId,
            notification.CreatedAt
        });

        builder.HasOne(notification => notification.User)
            .WithMany()
            .HasForeignKey(notification => notification.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(notification => notification.Actor)
            .WithMany()
            .HasForeignKey(notification => notification.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(notification => notification.Team)
            .WithMany()
            .HasForeignKey(notification => notification.TeamId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(notification => notification.Project)
            .WithMany()
            .HasForeignKey(notification => notification.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(notification => notification.Task)
            .WithMany()
            .HasForeignKey(notification => notification.TaskId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
