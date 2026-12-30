using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class UserMentionConfiguration
    : IEntityTypeConfiguration<UserMention>
{
    public void Configure(EntityTypeBuilder<UserMention> builder)
    {
        builder.ToTable("UserMentions");

        builder.HasKey(mention => mention.Id);

        builder.Property(mention => mention.Id)
            .ValueGeneratedNever();

        builder.Property(mention => mention.TaskId)
            .IsRequired();

        builder.Property(mention => mention.MentionedUserId)
            .IsRequired();

        builder.Property(mention => mention.MentionedByUserId)
            .IsRequired();

        builder.Property(mention => mention.CreatedAt)
            .IsRequired();

        builder.HasIndex(mention => new
        {
            mention.TaskId,
            mention.MentionedUserId
        })
            .IsUnique()
            .HasFilter("\"CommentId\" IS NULL");

        builder.HasIndex(mention => new
        {
            mention.CommentId,
            mention.MentionedUserId
        })
            .IsUnique()
            .HasFilter("\"CommentId\" IS NOT NULL");

        builder.HasIndex(mention => mention.MentionedUserId);

        builder.HasQueryFilter(mention => mention.Task!.DeletedAt == null);

        builder.HasOne(mention => mention.Task)
            .WithMany()
            .HasForeignKey(mention => mention.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TaskComment>()
            .WithMany()
            .HasForeignKey(mention => mention.CommentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(mention => mention.Team)
            .WithMany()
            .HasForeignKey(mention => mention.TeamId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(mention => mention.MentionedUser)
            .WithMany()
            .HasForeignKey(mention => mention.MentionedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(mention => mention.MentionedBy)
            .WithMany()
            .HasForeignKey(mention => mention.MentionedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
