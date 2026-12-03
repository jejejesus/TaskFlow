namespace Services.Application.DTOs.Users;

/// <summary>
/// PATCH: actualización parcial. Los campos ausentes no se modifican;
/// phoneNumber/profilePhotoUrl/secondSurname enviados como null se borran;
/// name/firstSurname reconstruyen el nombre completo junto con los valores actuales;
/// newPassword (alias: password) opcional; si se envía, currentPassword se verifica cuando se proporciona.
/// </summary>
public sealed record PatchUserRequest
{
    public Optional<string> Name { get; init; }

    public Optional<string> FirstSurname { get; init; }

    public Optional<string?> SecondSurname { get; init; }

    public Optional<string> Email { get; init; }

    public Optional<string?> PhoneNumber { get; init; }

    public Optional<string?> ProfilePhotoUrl { get; init; }

    public Optional<string> CurrentPassword { get; init; }

    public Optional<string> NewPassword { get; init; }

    /// <summary>Alias de NewPassword.</summary>
    public Optional<string> Password { get; init; }
}
