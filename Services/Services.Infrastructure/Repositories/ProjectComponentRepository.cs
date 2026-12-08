using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class ProjectComponentRepository(
    AppDbContext dbContext
) : IProjectComponentRepository
{
    public async Task AddAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default)
    {
        await dbContext.ProjectComponents.AddAsync(
            component,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        if (component.LeadUserId.HasValue)
        {
            await dbContext.Entry(component)
                .Reference(item => item.LeadUser)
                .LoadAsync(cancellationToken);
        }
    }

    public async Task<ProjectComponent?> GetByIdAsync(
        Guid componentId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectComponents
            .Include(component => component.LeadUser)
            .FirstOrDefaultAsync(
                component => component.Id == componentId
                    && component.ProjectId == projectId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectComponent>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectComponents
            .AsNoTracking()
            .Include(component => component.LeadUser)
            .Where(component => component.ProjectId == projectId)
            .OrderBy(component => component.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> NameExistsAsync(
        Guid projectId,
        string name,
        Guid? excludeComponentId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name?.Trim().ToLowerInvariant() ?? string.Empty;

        return await dbContext.ProjectComponents
            .AnyAsync(
                component => component.ProjectId == projectId
                    && component.Name.ToLower() == normalized
                    && (!excludeComponentId.HasValue
                        || component.Id != excludeComponentId.Value),
                cancellationToken);
    }

    public async Task UpdateAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default)
    {
        var leadChanged = dbContext.Entry(component)
            .Property(item => item.LeadUserId).IsModified;

        await dbContext.SaveChangesAsync(cancellationToken);

        if (!leadChanged)
        {
            return;
        }

        var lead = dbContext.Entry(component)
            .Reference(item => item.LeadUser);

        lead.IsLoaded = false;

        await lead.LoadAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        ProjectComponent component,
        CancellationToken cancellationToken = default)
    {
        dbContext.ProjectComponents.Remove(component);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
