using Services.Application.DTOs;
using Services.Application.DTOs.Trash;

namespace Services.Application.Interfaces.Services;

public interface ITrashService
{
    Task<PagedResponse<TrashedTaskResponse>> GetAsync(
        Guid userId,
        TrashQuery query,
        CancellationToken cancellationToken = default);

    Task<TrashedTaskResponse> GetByIdAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>Restaura la tarea y las subtareas que se eliminaron con ella.</summary>
    Task RestoreAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina definitivamente la tarea y todas sus subtareas.</summary>
    Task DeleteAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina definitivamente las tareas que ya cumplieron su plazo. Devuelve cuántas.
    /// </summary>
    Task<int> DeleteExpiredAsync(CancellationToken cancellationToken = default);
}
