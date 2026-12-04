using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams");

        builder.HasKey(team => team.Id);

        builder.Property(team => team.Id)
            .ValueGeneratedNever();

        builder.Property(team => team.Name)
            .HasConversion(
                name => name.Value,
                value => TeamName.Create(value))
            .HasMaxLength(TeamName.MaxLength)
            .IsRequired();

        builder.Property(team => team.Description)
            .HasMaxLength(Team.MaxDescriptionLength);

        builder.Property(team => team.OwnerId)
            .IsRequired();

        builder.Property(team => team.CreatedAt)
            .IsRequired();

        builder.Property(team => team.UpdatedAt)
            .IsRequired();

        builder.HasIndex(team => team.OwnerId);

        builder.HasMany(team => team.Memberships)
            .WithOne(membership => membership.Team)
            .HasForeignKey(membership => membership.TeamId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(team => team.Invitations)
            .WithOne(invitation => invitation.Team)
            .HasForeignKey(invitation => invitation.TeamId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
