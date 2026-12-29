using Services.Application.DTOs;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface ITaskHistoryRepository
{
    /// <summary>Se llama en la misma transacción que guarda los cambios.</summary>
    Task AddAsync(
        IReadOnlyCollection<TaskHistoryEntry> entries,
        CancellationToken cancellationToken = default);

    /// <summary>De la más reciente a la más antigua.</summary>
    Task<IReadOnlyList<TaskHistoryEntry>> GetByTaskIdAsync(
        Guid taskId,
        PageCursor? before,
        int limit,
        CancellationToken cancellationToken = default);
}
