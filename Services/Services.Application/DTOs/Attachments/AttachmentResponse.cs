namespace Services.Application.DTOs.Attachments;

/// <summary>
/// <c>PreviewUrl</c> es la ruta en la web de la versión reducida, o null si no es una imagen que
/// se pueda mostrar.
/// </summary>
public sealed record AttachmentResponse(
    Guid Id,
    Guid TaskId,
    string Name,
    string ContentType,
    long SizeBytes,
    string? PreviewUrl,
    Guid UploadedById,
    string UploadedByName,
    DateTimeOffset CreatedAt,
    bool CanDelete);
