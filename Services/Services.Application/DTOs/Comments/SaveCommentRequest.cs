namespace Services.Application.DTOs.Comments;

/// <summary>Texto del comentario, en Markdown.</summary>
public sealed record SaveCommentRequest(string? Body);
