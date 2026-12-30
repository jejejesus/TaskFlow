using Services.Application.DTOs.Tasks;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Interfaces.Repositories;

public interface ITaskRepository
{
    /// <summary>
    /// Ejecuta la acción en una transacción que bloquea estas tareas y sus subtareas, para que
    /// nadie más cambie su jerarquía mientras tanto. Las tareas se deben consultar dentro de la
    /// acción. Si falla, no se guarda nada. Sin tareas, solo ejecuta la acción en una transacción.
    /// </summary>
    Task<T> RunExclusiveAsync<T>(
        IReadOnlyCollection<Guid> taskIds,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TaskItem task,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskItem>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<TaskItem?> GetByIdAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lo que la persona puede hacer en la tarea, o null si no existe o no la puede ver. Siempre
    /// se lee de la base de datos, aunque ya se haya consultado antes.
    /// </summary>
    Task<TaskAccess?> GetAccessAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>Subtareas en orden de creación. Con includeTrash, también las de la papelera.</summary>
    Task<IReadOnlyList<TaskItem>> GetSubtasksAsync(
        Guid parentTaskId,
        bool includeTrash = false,
        CancellationToken cancellationToken = default);

    /// <summary>Avance de las tareas indicadas. Las que no tienen subtareas no aparecen.</summary>
    Task<IReadOnlyDictionary<Guid, SubtaskCounts>> GetSubtaskCountsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default);

    /// <summary>Guarda la tarea y los cambios en sus subtareas.</summary>
    Task UpdateAsync(
        TaskItem task,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina definitivamente la tarea y sus subtareas.</summary>
    Task DeleteAsync(
        TaskItem task,
        CancellationToken cancellationToken = default);

    Task<bool> ProjectExistsAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Estado del proyecto. Dentro de una transacción, además impide que se archive o se cierre
    /// hasta que termine.
    /// </summary>
    Task<ProjectLifecycleStatus?> LockProjectStatusAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetProjectTeamIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>Estatus del proyecto, por grupo y posición.</summary>
    Task<IReadOnlyList<ProjectStatus>> GetProjectStatusesAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    /// <summary>La lista, o null si no existe en ese proyecto.</summary>
    Task<ProjectList?> GetProjectListAsync(
        Guid projectId,
        Guid listId,
        CancellationToken cancellationToken = default);

    /// <summary>Tareas sin proyecto o de proyectos activos.</summary>
    Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId,
        TaskQueryRequest query,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedByProjectIdAsync(
        Guid projectId,
        Guid userId,
        TaskQueryRequest query,
        CancellationToken cancellationToken = default);
}