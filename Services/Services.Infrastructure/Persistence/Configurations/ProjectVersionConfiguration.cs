using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ProjectVersionConfiguration
    : IEntityTypeConfiguration<ProjectVersion>
{
    public void Configure(EntityTypeBuilder<ProjectVersion> builder)
    {
        builder.ToTable("ProjectVersions");

        builder.HasKey(version => version.Id);

        builder.Property(version => version.Id)
            .ValueGeneratedNever();

        builder.Property(version => version.ProjectId)
            .IsRequired();

        builder.Property(version => version.Name)
            .HasMaxLength(ProjectVersion.MaxNameLength)
            .IsRequired();

        builder.Property(version => version.Description)
            .HasMaxLength(ProjectVersion.MaxDescriptionLength);

        builder.Property(version => version.ReleaseDate);

        builder.Property(version => version.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(version => version.CreatedAt)
            .IsRequired();

        builder.Property(version => version.UpdatedAt)
            .IsRequired();

        builder.HasIndex(version => version.ProjectId);
        builder.HasIndex(version => new
        {
            version.ProjectId,
            version.Name
        })
            .IsUnique();
    }
}
