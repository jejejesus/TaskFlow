using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ProjectComponentConfiguration
    : IEntityTypeConfiguration<ProjectComponent>
{
    public void Configure(EntityTypeBuilder<ProjectComponent> builder)
    {
        builder.ToTable("ProjectComponents");

        builder.HasKey(component => component.Id);

        builder.Property(component => component.Id)
            .ValueGeneratedNever();

        builder.Property(component => component.ProjectId)
            .IsRequired();

        builder.Property(component => component.Name)
            .HasMaxLength(ProjectComponent.MaxNameLength)
            .IsRequired();

        builder.Property(component => component.Description)
            .HasMaxLength(ProjectComponent.MaxDescriptionLength);

        builder.Property(component => component.LeadUserId);

        builder.Property(component => component.CreatedAt)
            .IsRequired();

        builder.Property(component => component.UpdatedAt)
            .IsRequired();

        builder.HasIndex(component => component.ProjectId);
        builder.HasIndex(component => new
        {
            component.ProjectId,
            component.Name
        })
            .IsUnique();

        builder.HasOne(component => component.LeadUser)
            .WithMany()
            .HasForeignKey(component => component.LeadUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
