using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TeamMembershipConfiguration
    : IEntityTypeConfiguration<TeamMembership>
{
    public void Configure(EntityTypeBuilder<TeamMembership> builder)
    {
        builder.ToTable("TeamMemberships");

        builder.HasKey(membership => membership.Id);

        builder.Property(membership => membership.Id)
            .ValueGeneratedNever();

        builder.Property(membership => membership.TeamId)
            .IsRequired();

        builder.Property(membership => membership.UserId)
            .IsRequired();

        builder.Property(membership => membership.Role)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(membership => membership.JoinedAt)
            .IsRequired();

        builder.Property(membership => membership.UpdatedAt)
            .IsRequired();

        builder.HasIndex(membership => new
        {
            membership.TeamId,
            membership.UserId
        }).IsUnique();

        builder.HasIndex(membership => membership.UserId);

        builder.HasOne(membership => membership.User)
            .WithMany()
            .HasForeignKey(membership => membership.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
