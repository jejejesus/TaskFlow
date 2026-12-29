using Services.Application.DTOs;
using Services.Application.DTOs.Comments;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface ICommentRepository
{
    /// <summary>Comentarios anteriores a <paramref name="before"/>, del más reciente al más antiguo.</summary>
    Task<IReadOnlyList<TaskComment>> GetByTaskIdAsync(
        Guid taskId,
        PageCursor? before,
        int limit,
        CancellationToken cancellationToken = default);

    Task<int> CountByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>El comentario, o null si no existe en esa tarea.</summary>
    Task<TaskComment?> GetByIdAsync(
        Guid taskId,
        Guid commentId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskComment comment,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda los cambios del comentario y de sus reacciones.</summary>
    Task SaveChangesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Elimina el comentario con sus reacciones y menciones.</summary>
    Task DeleteAsync(
        TaskComment comment,
        CancellationToken cancellationToken = default);
}
