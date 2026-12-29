using Services.Application.DTOs.Dependencies;

namespace Services.Application.Interfaces.Services;

public interface ITaskDependencyService
{
    /// <summary>Por tipo y, dentro de cada uno, en orden de creación.</summary>
    Task<IReadOnlyList<TaskDependencyResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>Tareas con las que se puede relacionar.</summary>
    Task<IReadOnlyList<RelatedTaskResponse>> SearchCandidatesAsync(
        Guid userId,
        Guid taskId,
        string? search,
        CancellationToken cancellationToken = default);

    Task<TaskDependencyResponse> AddAsync(
        Guid userId,
        Guid taskId,
        AddTaskDependencyRequest request,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        Guid userId,
        Guid taskId,
        Guid dependencyId,
        CancellationToken cancellationToken = default);
}
