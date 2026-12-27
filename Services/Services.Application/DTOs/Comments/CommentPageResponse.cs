namespace Services.Application.DTOs.Comments;

/// <summary>
/// Comentarios, del más reciente al más antiguo. <c>NextCursor</c> es null si no hay anteriores.
/// </summary>
public sealed record CommentPageResponse(
    IReadOnlyList<CommentResponse> Items,
    string? NextCursor,
    int TotalCount);
