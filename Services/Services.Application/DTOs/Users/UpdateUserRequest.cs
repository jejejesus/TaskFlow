namespace Services.Application.DTOs.Users;

/// <summary>
/// PUT: actualiza el perfil del usuario con reemplazo de los campos enviados.
/// email/name/firstSurname se conservan si no se envían; si se envían, se validan y reemplazan;
/// los campos de nombre enviados reconstruyen el nombre completo (name y firstSurname juntos);
/// phoneNumber/profilePhotoUrl se conservan si no se envían; se borran si se envían como null;
/// newPassword (alias: password) opcional; si se envía, currentPassword se verifica cuando se proporciona.
/// </summary>
public sealed record UpdateUserRequest
{
    public string? Name { get; init; }

    public string? FirstSurname { get; init; }

    public string? SecondSurname { get; init; }

    public string? Email { get; init; }

    public Optional<string?> PhoneNumber { get; init; }

    public Optional<string?> ProfilePhotoUrl { get; init; }

    public string? CurrentPassword { get; init; }

    public string? NewPassword { get; init; }

    /// <summary>Alias de NewPassword.</summary>
    public string? Password { get; init; }
}
