using Services.Application.DTOs.Projects;

namespace Services.Application.Interfaces.Services;

public interface IProjectStatusService
{
    Task<IReadOnlyList<ProjectStatusResponse>> GetAllAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ProjectStatusResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateProjectStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<ProjectStatusResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid statusId,
        UpdateProjectStatusRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid statusId,
        Guid? moveTo,
        CancellationToken cancellationToken = default);
}
