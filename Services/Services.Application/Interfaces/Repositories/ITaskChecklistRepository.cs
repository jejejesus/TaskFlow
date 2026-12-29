using Services.Application.DTOs.Checklists;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface ITaskChecklistRepository
{
    /// <summary>Listas de la tarea en orden, con sus elementos.</summary>
    Task<IReadOnlyList<TaskChecklist>> GetByTaskIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>Avance de las tareas indicadas. Las que no tienen elementos no aparecen.</summary>
    Task<IReadOnlyDictionary<Guid, ChecklistCounts>> GetCountsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskChecklist checklist,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda los cambios en las listas y en sus elementos.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task RemoveAsync(
        TaskChecklist checklist,
        CancellationToken cancellationToken = default);
}
