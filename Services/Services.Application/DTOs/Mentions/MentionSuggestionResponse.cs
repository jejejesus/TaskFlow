namespace Services.Application.DTOs.Mentions;

public sealed record MentionSuggestionResponse(
    Guid UserId,
    string? FullName,
    string Email,
    string? ProfilePhotoUrl,
    string MentionHandle);
