namespace Services.Application.DTOs.Comments;

/// <summary><c>Cursor</c> es el <c>NextCursor</c> de la respuesta anterior.</summary>
public sealed record CommentQuery(
    string? Cursor = null,
    int PageSize = 20);
