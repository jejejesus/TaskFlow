using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class AuditLogEntryConfiguration
    : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("AuditLogEntries");

        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.Id)
            .ValueGeneratedNever();

        builder.Property(entry => entry.ActorUserId)
            .IsRequired();

        builder.Property(entry => entry.Action)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(entry => entry.EntityType)
            .HasMaxLength(AuditLogEntry.MaxEntityTypeLength)
            .IsRequired();

        builder.Property(entry => entry.Description)
            .HasMaxLength(AuditLogEntry.MaxDescriptionLength)
            .IsRequired();

        builder.Property(entry => entry.Metadata)
            .HasMaxLength(AuditLogEntry.MaxMetadataLength);

        builder.Property(entry => entry.CreatedAt)
            .IsRequired();

        builder.HasIndex(entry => new
        {
            entry.TeamId,
            entry.CreatedAt
        });

        builder.HasIndex(entry => new
        {
            entry.ActorUserId,
            entry.CreatedAt
        });

        builder.HasIndex(entry => new
        {
            entry.Action,
            entry.CreatedAt
        });

        builder.HasOne(entry => entry.Team)
            .WithMany()
            .HasForeignKey(entry => entry.TeamId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(entry => entry.Actor)
            .WithMany()
            .HasForeignKey(entry => entry.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
