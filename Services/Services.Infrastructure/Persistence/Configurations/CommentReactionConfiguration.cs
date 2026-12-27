using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class CommentReactionConfiguration
    : IEntityTypeConfiguration<CommentReaction>
{
    public void Configure(EntityTypeBuilder<CommentReaction> builder)
    {
        builder.ToTable("CommentReactions");

        builder.HasKey(reaction => new
        {
            reaction.CommentId,
            reaction.UserId,
            reaction.Emoji
        });

        builder.Property(reaction => reaction.Emoji)
            .HasMaxLength(CommentReaction.MaxEmojiLength);

        builder.Property(reaction => reaction.CreatedAt)
            .IsRequired();

        builder.HasOne<TaskComment>()
            .WithMany(comment => comment.Reactions)
            .HasForeignKey(reaction => reaction.CommentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(reaction => reaction.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
