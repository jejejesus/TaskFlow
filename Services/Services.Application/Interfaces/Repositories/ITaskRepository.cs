using Services.Application.DTOs.Tasks;
using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface ITaskRepository
{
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

    Task UpdateAsync(
        TaskItem task,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        TaskItem task,
        CancellationToken cancellationToken = default);

    Task<bool> ProjectExistsAsync(
        Guid projectId,
        Guid userId,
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