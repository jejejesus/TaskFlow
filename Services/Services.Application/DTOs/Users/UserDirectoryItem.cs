using Services.Domain.Enums;

namespace Services.Application.DTOs.Users;

public sealed record UserDirectoryItem(
    Guid Id,
    string? FullName,
    string Email,
    string? ProfilePhotoUrl,
    TeamRole? TeamRole);
