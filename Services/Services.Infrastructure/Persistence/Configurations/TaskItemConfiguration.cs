using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TaskItemConfiguration
    : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        // Impide que una versión anterior de la API guarde tareas sin número.
        builder.ToTable("Tasks", table =>
        {
            table.HasCheckConstraint(
                "CK_Tasks_Number",
                """("ProjectId" IS NULL) = ("Number" IS NULL)""");
            table.HasCheckConstraint(
                "CK_Tasks_Trash",
                """("DeletedAt" IS NULL) = ("DeletedById" IS NULL) AND ("DeletedAt" IS NOT NULL OR NOT "DeletedWithParent")""");
        });

        // Ninguna consulta ve las tareas de la papelera, salvo con IgnoreQueryFilters.
        builder.HasQueryFilter(task => task.DeletedAt == null);

        builder.HasKey(task => task.Id);

        builder.Property(task => task.Id)
            .ValueGeneratedNever();

        builder.ComplexProperty(task => task.Title, titleBuilder =>
        {
            titleBuilder.Property(t => t.Value)
                .HasColumnName("Title")
                .HasMaxLength(TaskTitle.MaxLength)
                .IsRequired();
        });

        builder.Property(task => task.Description)
            .HasConversion(
                description => description == null
                    ? null
                    : description.Value,
                value => value == null
                    ? null
                    : TaskDescription.Create(value))
            .HasMaxLength(TaskDescription.MaxLength);

        builder.Property(task => task.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(task => task.Priority)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(task => task.DueDate);

        builder.Property(task => task.UserId)
            .IsRequired();

        // El estatus y la lista dependen del proyecto. Si alguien lo cambia mientras otra persona
        // guarda la tarea, ese guardado se rechaza para no mezclar datos de dos proyectos.
        builder.Property(task => task.ProjectId)
            .IsConcurrencyToken();

        // Lo mismo si alguien la convierte en tarea o en subtarea mientras otra persona la guarda.
        builder.Property(task => task.ParentTaskId)
            .IsConcurrencyToken();

        builder.Ignore(task => task.OwnerId);
        builder.Ignore(task => task.SpaceId);
        builder.Ignore(task => task.Identifier);
        builder.Ignore(task => task.IsInTrash);

        // Con valor predeterminado, para que una versión anterior de la API pueda crear tareas.
        builder.Property(task => task.DeletedWithParent)
            .HasDefaultValue(false);

        builder.Property(task => task.CreatedAt)
            .IsRequired();

        builder.Property(task => task.UpdatedAt)
            .IsRequired();

        builder.HasIndex(task => task.UserId);
        builder.HasIndex(task => new
        {
            task.UserId,
            task.Status
        });

        builder.HasIndex(task => task.DeletedAt)
            .HasFilter("""
                "DeletedAt" IS NOT NULL
                """);

        builder.HasOne(task => task.DeletedBy)
            .WithMany()
            .HasForeignKey(task => task.DeletedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(task => task.Project)
            .WithMany(project => project.Tasks)
            .HasForeignKey(task => task.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(task => task.ProjectStatus)
            .WithMany()
            .HasForeignKey(task => task.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(task => task.List)
            .WithMany()
            .HasForeignKey(task => task.ListId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(task => task.ParentTask)
            .WithMany()
            .HasForeignKey(task => task.ParentTaskId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(task => task.Creator)
            .WithMany()
            .HasForeignKey(task => task.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}