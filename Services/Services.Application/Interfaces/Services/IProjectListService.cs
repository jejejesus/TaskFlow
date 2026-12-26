using Services.Application.DTOs.Projects;

namespace Services.Application.Interfaces.Services;

public interface IProjectListService
{
    Task<IReadOnlyList<ProjectListResponse>> GetAllAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ProjectListResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateProjectListRequest request,
        CancellationToken cancellationToken = default);

    Task<ProjectListResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid listId,
        UpdateProjectListRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid listId,
        CancellationToken cancellationToken = default);
}
