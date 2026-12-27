namespace Services.Application.DTOs.Mentions;

public sealed record UserMentionResponse(
    Guid Id,
    Guid TaskId,
    Guid? CommentId,
    Guid? TeamId,
    Guid MentionedUserId,
    string? MentionedUserName,
    Guid MentionedByUserId,
    string? MentionedByName,
    DateTimeOffset CreatedAt);
