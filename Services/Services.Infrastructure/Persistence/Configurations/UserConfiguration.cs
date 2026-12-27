using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(user => user.Id);

        builder.Property(user => user.Id)
            .ValueGeneratedNever();

        // UserFullName -> columnas escalares Name / FirstSurname / SecondSurname.
        builder.Property(user => user.Name)
            .HasMaxLength((int)(UserFullName.MaxLength * 1.5));

        builder.Property(user => user.FirstSurname)
            .HasMaxLength(UserFullName.MaxLength);

        builder.Property(user => user.SecondSurname)
            .HasMaxLength(UserFullName.MaxLength);

        builder.Ignore(user => user.FullName);

        // Email value object -> columna Email (única).
        builder.Property(user => user.Email)
            .HasConversion(
                email => email.Value,
                value => Email.Create(value))
            .HasMaxLength(254)
            .IsRequired();

        // PhoneNumber value object -> columna PhoneNumber.
        builder.Property(user => user.PhoneNumber)
            .HasConversion(
                phone => phone == null ? null : phone.Value,
                value => value == null ? null : PhoneNumber.Create(value))
            .HasMaxLength(PhoneNumber.MaxLength);

        // ProfilePhotoUrl value object -> columna ProfilePhotoUrl.
        builder.Property(user => user.ProfilePhotoUrl)
            .HasConversion(
                photo => photo == null ? null : photo.Value,
                value => value == null ? null : ProfilePhotoUrl.Create(value))
            .HasMaxLength(ProfilePhotoUrl.MaxLength);

        builder.Property(user => user.TimeZone)
            .HasMaxLength(User.TimeZoneMaxLength);

        builder.Property(user => user.PasswordHash)
            .IsRequired()
            .HasMaxLength(User.PasswordHashMaxLength);

        builder.Property(user => user.AccessFailedCount)
            .IsRequired();

        builder.Property(user => user.LockoutEnd);

        builder.Property(user => user.CreatedAt)
            .IsRequired();

        builder.Property(user => user.UpdatedAt)
            .IsRequired();

        builder.HasIndex(user => user.Email)
            .IsUnique();
    }
}
