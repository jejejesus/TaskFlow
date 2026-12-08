using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IProjectVersionRepository
{
    Task AddAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default);

    Task<ProjectVersion?> GetByIdAsync(
        Guid versionId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectVersion>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(
        Guid projectId,
        string name,
        Guid? excludeVersionId = null,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default);
}
