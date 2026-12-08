using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ProjectConfiguration
    : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");

        builder.HasKey(project => project.Id);

        builder.Property(project => project.Id)
            .ValueGeneratedNever();

        builder.Property(project => project.Name)
            .HasConversion(
                name => name.Value,
                value => ProjectName.Create(value))
            .HasMaxLength(ProjectName.MaxLength)
            .IsRequired();

        builder.Property(project => project.Description)
            .HasMaxLength(1000);

        builder.Property(project => project.Color)
            .HasMaxLength(7)
            .IsRequired();

        builder.Property(project => project.Key)
            .HasConversion(
                key => key.Value,
                value => ProjectKey.Create(value))
            .HasMaxLength(ProjectKey.MaxLength)
            .IsRequired();

        builder.Property(project => project.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(project => project.Template)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(project => project.UserId)
            .IsRequired();

        builder.Property(project => project.TeamId);

        builder.Property(project => project.LeadUserId);

        builder.Property(project => project.NextIssueNumber)
            .IsRequired();

        builder.Property(project => project.CreatedAt)
            .IsRequired();

        builder.Property(project => project.UpdatedAt)
            .IsRequired();

        builder.HasIndex(project => project.UserId);
        builder.HasIndex(project => project.TeamId);
        builder.HasIndex(project => project.Key)
            .IsUnique();

        builder.HasOne(project => project.Team)
            .WithMany(team => team.Projects)
            .HasForeignKey(project => project.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(project => project.LeadUser)
            .WithMany()
            .HasForeignKey(project => project.LeadUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(project => project.Settings)
            .WithOne(settings => settings.Project)
            .HasForeignKey<ProjectSettings>(settings => settings.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(project => project.Components)
            .WithOne(component => component.Project)
            .HasForeignKey(component => component.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(project => project.Versions)
            .WithOne(version => version.Project)
            .HasForeignKey(version => version.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}