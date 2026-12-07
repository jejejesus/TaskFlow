namespace Services.Application.DTOs.Mentions;

public sealed record UserMentionResponse(
    Guid Id,
    Guid TaskId,
    Guid? TeamId,
    Guid MentionedUserId,
    string? MentionedUserName,
    Guid MentionedByUserId,
    string? MentionedByName,
    DateTimeOffset CreatedAt);
