namespace Services.Application.DTOs.Users;

public sealed record UserResponse(
    Guid Id,
    string? Name,
    string? FirstSurname,
    string? SecondSurname,
    string? FullName,
    string Email,
    string? PhoneNumber,
    string? ProfilePhotoUrl,
    string? TimeZone,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
