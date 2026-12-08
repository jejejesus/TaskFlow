using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ProjectSettingsConfiguration
    : IEntityTypeConfiguration<ProjectSettings>
{
    public void Configure(EntityTypeBuilder<ProjectSettings> builder)
    {
        builder.ToTable("ProjectSettings");

        builder.HasKey(settings => settings.ProjectId);

        builder.Property(settings => settings.ProjectId)
            .ValueGeneratedNever();

        builder.Property(settings => settings.EnableBoard)
            .IsRequired();

        builder.Property(settings => settings.EnableSprints)
            .IsRequired();

        builder.Property(settings => settings.EnableComponents)
            .IsRequired();

        builder.Property(settings => settings.EnableVersions)
            .IsRequired();
    }
}
