using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class StoredFileConfiguration
    : IEntityTypeConfiguration<StoredFile>
{
    public void Configure(EntityTypeBuilder<StoredFile> builder)
    {
        builder.ToTable("StoredFiles");

        builder.HasKey(file => file.Id);

        builder.Property(file => file.Id)
            .ValueGeneratedNever();

        builder.Property(file => file.Key)
            .IsRequired()
            .HasMaxLength(StoredFile.MaxKeyLength);

        builder.Property(file => file.ContentType)
            .IsRequired()
            .HasMaxLength(StoredFile.MaxContentTypeLength);

        builder.Property(file => file.Purpose)
            .HasConversion<int>();

        builder.HasIndex(file => file.Key)
            .IsUnique();

        builder.HasIndex(file => file.UploadedByUserId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(file => file.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Los datos deben sobrevivir a la tarea, para poder borrar el contenido.
        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(file => file.TaskId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
