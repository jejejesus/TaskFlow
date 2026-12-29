using Services.Application.DTOs.Dependencies;
using Services.Application.DTOs.Links;

namespace Services.Application.Interfaces.Services;

public interface ITaskLinkService
{
    /// <summary>Por tipo y, dentro de cada uno, en orden de creación.</summary>
    Task<IReadOnlyList<TaskLinkResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    /// <summary>Tareas con las que se puede vincular.</summary>
    Task<IReadOnlyList<RelatedTaskResponse>> SearchCandidatesAsync(
        Guid userId,
        Guid taskId,
        string? search,
        CancellationToken cancellationToken = default);

    Task<TaskLinkResponse> AddAsync(
        Guid userId,
        Guid taskId,
        AddTaskLinkRequest request,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        Guid userId,
        Guid taskId,
        Guid linkId,
        CancellationToken cancellationToken = default);
}
