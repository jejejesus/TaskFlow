using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskAttachmentConfiguration
    : IEntityTypeConfiguration<TaskAttachment>
{
    public void Configure(EntityTypeBuilder<TaskAttachment> builder)
    {
        builder.ToTable("TaskAttachments");

        builder.HasKey(attachment => attachment.Id);

        builder.Property(attachment => attachment.Id)
            .ValueGeneratedNever();

        builder.Property(attachment => attachment.Name)
            .HasMaxLength(TaskAttachment.MaxNameLength)
            .IsRequired();

        builder.HasIndex(attachment => new
        {
            attachment.TaskId,
            attachment.CreatedAt
        });

        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(attachment => attachment.TaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(attachment => attachment.File)
            .WithOne()
            .HasForeignKey<TaskAttachment>(attachment => attachment.FileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(attachment => attachment.PreviewFile)
            .WithOne()
            .HasForeignKey<TaskAttachment>(attachment => attachment.PreviewFileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(attachment => attachment.UploadedBy)
            .WithMany()
            .HasForeignKey(attachment => attachment.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
