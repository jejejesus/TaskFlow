using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class ProjectVersionRepository(
    AppDbContext dbContext
) : IProjectVersionRepository
{
    public async Task AddAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ProjectVersions.AddAsync(
            version,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ProjectVersion?> GetByIdAsync(
        Guid versionId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectVersions
            .FirstOrDefaultAsync(
                version => version.Id == versionId
                    && version.ProjectId == projectId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectVersion>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectVersions
            .AsNoTracking()
            .Where(version => version.ProjectId == projectId)
            .OrderByDescending(version => version.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> NameExistsAsync(
        Guid projectId,
        string name,
        Guid? excludeVersionId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name?.Trim().ToLowerInvariant() ?? string.Empty;

        return await dbContext.ProjectVersions
            .AnyAsync(
                version => version.ProjectId == projectId
                    && version.Name.ToLower() == normalized
                    && (!excludeVersionId.HasValue
                        || version.Id != excludeVersionId.Value),
                cancellationToken);
    }

    public async Task UpdateAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        ProjectVersion version,
        CancellationToken cancellationToken = default)
    {
        dbContext.ProjectVersions.Remove(version);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
