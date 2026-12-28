using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ProjectTaskCounterConfiguration
    : IEntityTypeConfiguration<ProjectTaskCounter>
{
    public void Configure(EntityTypeBuilder<ProjectTaskCounter> builder)
    {
        builder.ToTable("ProjectTaskCounters");

        builder.HasKey(counter => counter.ProjectId);

        builder.Property(counter => counter.ProjectId)
            .ValueGeneratedNever();

        builder.HasOne<Project>()
            .WithOne()
            .HasForeignKey<ProjectTaskCounter>(counter => counter.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
