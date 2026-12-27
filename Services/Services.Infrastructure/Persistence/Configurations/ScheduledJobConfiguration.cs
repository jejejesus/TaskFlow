using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ScheduledJobConfiguration
    : IEntityTypeConfiguration<ScheduledJob>
{
    public void Configure(EntityTypeBuilder<ScheduledJob> builder)
    {
        builder.ToTable("ScheduledJobs");

        builder.HasKey(job => job.Name);

        builder.Property(job => job.Name)
            .HasMaxLength(ScheduledJob.MaxNameLength);
    }
}
