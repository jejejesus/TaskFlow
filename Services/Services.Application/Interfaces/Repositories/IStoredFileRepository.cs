using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IStoredFileRepository
{
    Task<StoredFile?> GetByIdAsync(
        Guid fileId,
        CancellationToken cancellationToken = default);

    /// <summary>Cuántos de estos archivos son imágenes para los comentarios de la tarea.</summary>
    Task<int> CountCommentImagesAsync(
        Guid taskId,
        IReadOnlyCollection<Guid> fileIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Archivos creados antes de <paramref name="createdBefore"/> que nadie usa.
    /// </summary>
    Task<IReadOnlyList<StoredFile>> GetUnusedAsync(
        DateTimeOffset createdBefore,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        StoredFile file,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina los datos del archivo. No falla si ya no existen.</summary>
    Task DeleteAsync(
        Guid fileId,
        CancellationToken cancellationToken = default);
}
