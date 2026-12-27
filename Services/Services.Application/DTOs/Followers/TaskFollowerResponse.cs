namespace Services.Application.DTOs.Followers;

/// <summary><paramref name="Name"/> es el nombre o, si no lo tiene, el correo.</summary>
public sealed record TaskFollowerResponse(
    Guid UserId,
    string Name,
    string? ProfilePhotoUrl);
