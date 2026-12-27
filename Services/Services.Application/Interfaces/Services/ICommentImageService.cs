using Services.Application.DTOs.Comments;

namespace Services.Application.Interfaces.Services;

public interface ICommentImageService
{
    /// <summary>
    /// Guarda una imagen para usarla en un comentario de la tarea. Si ningún comentario la usa,
    /// la limpieza la elimina después de un día.
    /// </summary>
    Task<CommentImageResponse> UploadAsync(
        Guid userId,
        Guid taskId,
        byte[] content,
        CancellationToken cancellationToken = default);
}
