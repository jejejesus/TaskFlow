using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class PendingEmailConfiguration
    : IEntityTypeConfiguration<PendingEmail>
{
    public void Configure(EntityTypeBuilder<PendingEmail> builder)
    {
        builder.ToTable("PendingEmails");

        builder.HasKey(email => email.Id);

        builder.Property(email => email.Id)
            .ValueGeneratedNever();

        builder.Property(email => email.Recipient)
            .HasMaxLength(PendingEmail.MaxRecipientLength)
            .IsRequired();

        builder.Property(email => email.Subject)
            .HasMaxLength(Notification.MaxTitleLength)
            .IsRequired();

        builder.Property(email => email.Body)
            .HasMaxLength(Notification.MaxMessageLength)
            .IsRequired();

        builder.HasIndex(email => email.NextAttemptAt);
    }
}
