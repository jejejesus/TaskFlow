using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskNumberConfiguration
    : IEntityTypeConfiguration<TaskNumber>
{
    public void Configure(EntityTypeBuilder<TaskNumber> builder)
    {
        builder.ToTable("TaskNumbers");

        builder.HasKey(number => new
        {
            number.ProjectId,
            number.Number
        });

        builder.Property(number => number.Number)
            .ValueGeneratedNever();

        // Una tarea recupera su número al regresar a un proyecto, así que solo tiene uno en cada uno.
        builder.HasIndex(number => new
            {
                number.TaskId,
                number.ProjectId
            })
            .IsUnique();

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(number => number.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TaskItem>()
            .WithMany()
            .HasForeignKey(number => number.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
