using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ProjectStatusConfiguration
    : IEntityTypeConfiguration<ProjectStatus>
{
    public void Configure(EntityTypeBuilder<ProjectStatus> builder)
    {
        builder.ToTable("ProjectStatuses");

        builder.HasKey(status => status.Id);

        builder.Property(status => status.Id)
            .ValueGeneratedNever();

        builder.Property(status => status.Name)
            .HasMaxLength(ProjectStatus.MaxNameLength)
            .IsRequired();

        builder.Property(status => status.NormalizedName)
            .HasMaxLength(ProjectStatus.MaxNameLength)
            .IsRequired();

        builder.Property(status => status.Color)
            .HasMaxLength(7)
            .IsRequired();

        builder.Property(status => status.Group)
            .HasConversion<int>()
            .IsRequired();

        builder.HasIndex(status => new
        {
            status.ProjectId,
            status.NormalizedName
        }).IsUnique();

        builder.HasOne<Project>()
            .WithMany(project => project.Statuses)
            .HasForeignKey(status => status.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
