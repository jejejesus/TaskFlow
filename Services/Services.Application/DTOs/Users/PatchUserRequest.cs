namespace Services.Application.DTOs.Users;

/// <summary>
/// PATCH: actualización parcial. Los campos ausentes no se modifican;
/// phoneNumber/profilePhotoUrl/secondSurname enviados como null se borran;
/// name/firstSurname reconstruyen el nombre completo junto con los valores actuales;
/// newPassword (alias: password) opcional; si se envía, currentPassword es obligatorio y se verifica.
/// </summary>
public sealed record PatchUserRequest
{
    public Optional<string> Name { get; init; }

    public Optional<string> FirstSurname { get; init; }

    public Optional<string?> SecondSurname { get; init; }

    public Optional<string> Email { get; init; }

    public Optional<string?> PhoneNumber { get; init; }

    public Optional<string?> ProfilePhotoUrl { get; init; }

    /// <summary>Nombre de la zona en la base de datos IANA, como America/Mexico_City.</summary>
    public Optional<string> TimeZone { get; init; }

    public Optional<string> CurrentPassword { get; init; }

    public Optional<string> NewPassword { get; init; }

    /// <summary>Alias de NewPassword.</summary>
    public Optional<string> Password { get; init; }
}
