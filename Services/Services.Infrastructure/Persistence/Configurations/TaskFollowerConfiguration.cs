using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskFollowerConfiguration
    : IEntityTypeConfiguration<TaskFollower>
{
    public void Configure(EntityTypeBuilder<TaskFollower> builder)
    {
        builder.ToTable("TaskFollowers");

        builder.HasKey(follower => new
        {
            follower.TaskId,
            follower.UserId
        });

        builder.Property(follower => follower.IsFollowing)
            .IsRequired();

        builder.Property(follower => follower.AppliedReasons)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(follower => follower.UpdatedAt)
            .IsRequired();

        builder.HasIndex(follower => follower.UserId);

        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(follower => follower.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(follower => follower.User)
            .WithMany()
            .HasForeignKey(follower => follower.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
