using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class NotificationPreferenceConfiguration
    : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable("NotificationPreferences");

        builder.HasKey(preferences => preferences.UserId);

        builder.Property(preferences => preferences.UserId)
            .ValueGeneratedNever();

        builder.Property(preferences => preferences.EmailEnabled)
            .IsRequired();

        builder.Property(preferences => preferences.EmailForMentions)
            .IsRequired();

        builder.Property(preferences => preferences.EmailForInvitations)
            .IsRequired();

        builder.Property(preferences => preferences.EmailForTeamActivity)
            .IsRequired();

        builder.Property(preferences => preferences.EmailForAssignments)
            .IsRequired();

        builder.Property(preferences => preferences.EmailForComments)
            .IsRequired();

        builder.Property(preferences => preferences.EmailForDueDates)
            .IsRequired();

        builder.Property(preferences => preferences.UpdatedAt)
            .IsRequired();

        builder.HasOne(preferences => preferences.User)
            .WithMany()
            .HasForeignKey(preferences => preferences.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
