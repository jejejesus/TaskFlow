namespace Services.Application.DTOs.Tasks;

/// <summary><paramref name="Name"/> es el nombre o, si no lo tiene, el correo.</summary>
public sealed record TaskAssigneeResponse(
    Guid UserId,
    string Name,
    string? ProfilePhotoUrl);
