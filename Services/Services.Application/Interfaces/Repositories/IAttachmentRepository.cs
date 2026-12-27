using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IAttachmentRepository
{
    /// <summary>Adjuntos de la tarea, del más antiguo al más reciente.</summary>
    Task<IReadOnlyList<TaskAttachment>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<int> CountByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>El adjunto, o null si no existe en esa tarea.</summary>
    Task<TaskAttachment?> GetByIdAsync(
        Guid taskId,
        Guid attachmentId,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda el adjunto. Sus archivos ya deben existir.</summary>
    Task AddAsync(
        TaskAttachment attachment,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina el adjunto, pero no sus archivos.</summary>
    Task DeleteAsync(
        Guid attachmentId,
        CancellationToken cancellationToken = default);
}
