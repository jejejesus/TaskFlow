using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class CommentImageConfiguration
    : IEntityTypeConfiguration<CommentImage>
{
    public void Configure(EntityTypeBuilder<CommentImage> builder)
    {
        builder.ToTable("CommentImages");

        builder.HasKey(image => new
        {
            image.CommentId,
            image.FileId
        });

        builder.HasOne<TaskComment>()
            .WithMany(comment => comment.Images)
            .HasForeignKey(image => image.CommentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<StoredFile>()
            .WithMany()
            .HasForeignKey(image => image.FileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
