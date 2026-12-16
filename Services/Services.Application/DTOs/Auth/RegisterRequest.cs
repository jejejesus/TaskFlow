namespace Services.Application.DTOs.Auth;

public sealed record RegisterRequest(
    string Email,
    string Password,
    string Name,
    string FirstSurname,
    string? SecondSurname = null,
    string? PhoneNumber = null,
    string? ProfilePhotoUrl = null);
