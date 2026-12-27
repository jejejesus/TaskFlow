namespace Services.Application.DTOs.Comments;

public sealed record CommentResponse(
    Guid Id,
    Guid TaskId,
    string Body,
    Guid AuthorId,
    string AuthorName,
    string? AuthorPhotoUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    IReadOnlyList<CommentReactionResponse> Reactions,
    bool CanEdit,
    bool CanDelete);

/// <summary>Reacciones con el mismo emoji.</summary>
public sealed record CommentReactionResponse(
    string Emoji,
    int Count,
    bool ReactedByMe);
