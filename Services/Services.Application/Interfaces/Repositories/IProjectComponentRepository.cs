using Services.Domain.Entities;

namespace Services.Application.Interfaces.Repositories;

public interface IProjectComponentRepository
{
    Task AddAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default);

    Task<ProjectComponent?> GetByIdAsync(
        Guid componentId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectComponent>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(
        Guid projectId,
        string name,
        Guid? excludeComponentId = null,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default);
}
