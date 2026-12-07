using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ActivityEventConfiguration
    : IEntityTypeConfiguration<ActivityEvent>
{
    public void Configure(EntityTypeBuilder<ActivityEvent> builder)
    {
        builder.ToTable("ActivityEvents");

        builder.HasKey(activityEvent => activityEvent.Id);

        builder.Property(activityEvent => activityEvent.Id)
            .ValueGeneratedNever();

        builder.Property(activityEvent => activityEvent.ActorUserId)
            .IsRequired();

        builder.Property(activityEvent => activityEvent.Type)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(activityEvent => activityEvent.Message)
            .HasMaxLength(ActivityEvent.MaxMessageLength)
            .IsRequired();

        builder.Property(activityEvent => activityEvent.Metadata)
            .HasMaxLength(ActivityEvent.MaxMetadataLength);

        builder.Property(activityEvent => activityEvent.CreatedAt)
            .IsRequired();

        builder.HasIndex(activityEvent => new
        {
            activityEvent.TeamId,
            activityEvent.CreatedAt
        });

        builder.HasIndex(activityEvent => new
        {
            activityEvent.ProjectId,
            activityEvent.CreatedAt
        });

        builder.HasIndex(activityEvent => new
        {
            activityEvent.ActorUserId,
            activityEvent.CreatedAt
        });

        builder.HasOne(activityEvent => activityEvent.Actor)
            .WithMany()
            .HasForeignKey(activityEvent => activityEvent.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(activityEvent => activityEvent.Team)
            .WithMany()
            .HasForeignKey(activityEvent => activityEvent.TeamId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(activityEvent => activityEvent.Project)
            .WithMany()
            .HasForeignKey(activityEvent => activityEvent.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(activityEvent => activityEvent.Task)
            .WithMany()
            .HasForeignKey(activityEvent => activityEvent.TaskId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
