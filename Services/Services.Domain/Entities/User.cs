using Services.Domain.ValueObjects;

namespace Services.Domain.Entities;

public sealed class User
{
    public const int MaxFailedAccessAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    public const int PasswordHashMaxLength = 512;
    public const int TimeZoneMaxLength = 64;

    public Guid Id { get; private set; }

    // UserFullName se almacena en columnas escalares; la propiedad
    // FullName reconstruye el value object.
    public string? Name { get; private set; }

    public string? FirstSurname { get; private set; }

    public string? SecondSurname { get; private set; }

    public UserFullName? FullName =>
        string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(FirstSurname)
            ? null
            : UserFullName.Create(Name, FirstSurname, SecondSurname);

    public Email Email { get; private set; } = null!;

    public PhoneNumber? PhoneNumber { get; private set; }

    public ProfilePhotoUrl? ProfilePhotoUrl { get; private set; }

    /// <summary>
    /// Zona horaria del navegador, como America/Mexico_City. Es null si todavía no se conoce.
    /// </summary>
    public string? TimeZone { get; private set; }

    public string PasswordHash { get; private set; } = null!;

    public int AccessFailedCount { get; private set; }

    public DateTimeOffset? LockoutEnd { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private User()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private User(
        Email email,
        string passwordHash,
        UserFullName? fullName,
        PhoneNumber? phoneNumber,
        ProfilePhotoUrl? profilePhotoUrl)
    {
        ArgumentNullException.ThrowIfNull(email);

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException(
                "El hash de la contraseña es obligatorio.",
                nameof(passwordHash));
        }

        Id = Guid.NewGuid();
        Email = email;
        PasswordHash = passwordHash;
        PhoneNumber = phoneNumber;
        ProfilePhotoUrl = profilePhotoUrl;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        ApplyFullName(fullName);
    }

    public static User Create(
        Email email,
        string passwordHash,
        UserFullName? fullName = null,
        PhoneNumber? phoneNumber = null,
        ProfilePhotoUrl? profilePhotoUrl = null)
    {
        return new User(
            email,
            passwordHash,
            fullName,
            phoneNumber,
            profilePhotoUrl);
    }

    public void ChangeFullName(UserFullName? fullName)
    {
        ApplyFullName(fullName);
        Touch();
    }

    public void ChangeEmail(Email email)
    {
        ArgumentNullException.ThrowIfNull(email);

        Email = email;
        Touch();
    }

    public void ChangePhoneNumber(PhoneNumber? phoneNumber)
    {
        PhoneNumber = phoneNumber;
        Touch();
    }

    public void ChangeProfilePhoto(ProfilePhotoUrl? profilePhotoUrl)
    {
        ProfilePhotoUrl = profilePhotoUrl;
        Touch();
    }

    public void ChangeTimeZone(string timeZone)
    {
        if (string.IsNullOrWhiteSpace(timeZone)
            || timeZone.Length > TimeZoneMaxLength
            || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out _))
        {
            throw new ArgumentException(
                "La zona horaria no es válida.",
                nameof(timeZone));
        }

        if (TimeZone == timeZone)
        {
            return;
        }

        TimeZone = timeZone;
        Touch();
    }

    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException(
                "El hash de la contraseña es obligatorio.",
                nameof(passwordHash));
        }

        PasswordHash = passwordHash;
        Touch();
    }

    public bool IsLockedOut(DateTimeOffset utcNow)
    {
        return LockoutEnd.HasValue && LockoutEnd.Value > utcNow;
    }

    public void RegisterFailedAccess(DateTimeOffset utcNow)
    {
        AccessFailedCount++;

        if (AccessFailedCount >= MaxFailedAccessAttempts)
        {
            LockoutEnd = utcNow.Add(LockoutDuration);
            AccessFailedCount = 0;
        }

        Touch();
    }

    public void ResetAccessFailures()
    {
        AccessFailedCount = 0;
        LockoutEnd = null;
    }

    private void ApplyFullName(UserFullName? fullName)
    {
        Name = fullName?.Name;
        FirstSurname = fullName?.FirstSurname;
        SecondSurname = fullName?.SecondSurname;
    }

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
