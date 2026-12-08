using Services.Application.DTOs.Projects;

namespace Services.Application.Interfaces.Services;

public interface IProjectComponentService
{
    Task<IReadOnlyList<ProjectComponentResponse>> GetByProjectAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ProjectComponentResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateProjectComponentRequest request,
        CancellationToken cancellationToken = default);

    Task<ProjectComponentResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid componentId,
        UpdateProjectComponentRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid componentId,
        CancellationToken cancellationToken = default);
}
