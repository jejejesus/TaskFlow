using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeProjectVersionRepository : IProjectVersionRepository
{
    public List<ProjectVersion> Versions { get; } = new();

    public Task AddAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default)
    {
        Versions.Add(version);
        return Task.CompletedTask;
    }

    public Task<ProjectVersion?> GetByIdAsync(
        Guid versionId,
        Guid projectId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Versions.FirstOrDefault(
            version => version.Id == versionId
                && version.ProjectId == projectId));

    public Task<IReadOnlyList<ProjectVersion>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<ProjectVersion>>(
            Versions.Where(version => version.ProjectId == projectId)
                .OrderByDescending(version => version.CreatedAt)
                .ToList());

    public Task<bool> NameExistsAsync(
        Guid projectId,
        string name,
        Guid? excludeVersionId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim();

        return Task.FromResult(Versions.Any(version =>
            version.ProjectId == projectId
            && string.Equals(version.Name, normalized, StringComparison.OrdinalIgnoreCase)
            && (!excludeVersionId.HasValue
                || version.Id != excludeVersionId.Value)));
    }

    public Task UpdateAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default)
    {
        Versions.Remove(version);
        return Task.CompletedTask;
    }
}
