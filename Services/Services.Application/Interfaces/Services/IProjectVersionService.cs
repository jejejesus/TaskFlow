using Services.Application.DTOs.Projects;

namespace Services.Application.Interfaces.Services;

public interface IProjectVersionService
{
    Task<IReadOnlyList<ProjectVersionResponse>> GetByProjectAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ProjectVersionResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateProjectVersionRequest request,
        CancellationToken cancellationToken = default);

    Task<ProjectVersionResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid versionId,
        UpdateProjectVersionRequest request,
        CancellationToken cancellationToken = default);

    Task<ProjectVersionResponse> ReleaseAsync(
        Guid userId,
        Guid projectId,
        Guid versionId,
        DateTimeOffset? releaseDate,
        CancellationToken cancellationToken = default);

    Task<ProjectVersionResponse> ArchiveAsync(
        Guid userId,
        Guid projectId,
        Guid versionId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid versionId,
        CancellationToken cancellationToken = default);
}
