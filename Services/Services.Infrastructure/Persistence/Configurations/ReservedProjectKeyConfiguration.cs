using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class ReservedProjectKeyConfiguration
    : IEntityTypeConfiguration<ReservedProjectKey>
{
    public void Configure(EntityTypeBuilder<ReservedProjectKey> builder)
    {
        builder.ToTable("ProjectKeys");

        builder.HasKey(reserved => new
        {
            reserved.SpaceId,
            reserved.Key
        });

        builder.Property(reserved => reserved.Key)
            .HasMaxLength(ProjectKey.MaxLength);

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(reserved => reserved.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
