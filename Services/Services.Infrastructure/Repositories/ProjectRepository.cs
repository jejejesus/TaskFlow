using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class ProjectRepository(
    AppDbContext dbContext
) : IProjectRepository
{
    public async Task AddAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Projects.AddAsync(
            project,
            cancellationToken
        );

        await dbContext.SaveChangesAsync(cancellationToken);

        if (project.TeamId.HasValue)
        {
            await dbContext.Entry(project)
                .Reference(item => item.Team)
                .LoadAsync(cancellationToken);
        }

        if (project.LeadUserId.HasValue)
        {
            await dbContext.Entry(project)
                .Reference(item => item.LeadUser)
                .LoadAsync(cancellationToken);
        }
    }

    public async Task<IReadOnlyList<Project>> GetAllByUserIdAsync(
    Guid userId,
    CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AsNoTracking()
            .Include(project => project.Team)
            .Include(project => project.LeadUser)
            .Include(project => project.Settings)
            .Where(project => project.Status != ProjectStatus.Deleted
                && ((project.TeamId == null
                        && project.UserId == userId)
                    || (project.TeamId != null
                        && dbContext.TeamMemberships.Any(
                            membership => membership.TeamId == project.TeamId
                                && membership.UserId == userId))))
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Project>> GetByTeamIdAsync(
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AsNoTracking()
            .Include(project => project.Team)
            .Include(project => project.LeadUser)
            .Include(project => project.Settings)
            .Where(project => project.TeamId == teamId
                && project.Status != ProjectStatus.Deleted)
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> KeyExistsAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var projectKey = ProjectKey.Create(key);

        return await dbContext.Projects
            .AnyAsync(
                project => project.Key == projectKey,
                cancellationToken);
    }

    public async Task<Project?> GetByIdAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .Include(project => project.Team)
            .Include(project => project.LeadUser)
            .Include(project => project.Settings)
            .FirstOrDefaultAsync(
                project => project.Id == projectId
                    && project.Status != ProjectStatus.Deleted
                    && ((project.TeamId == null
                            && project.UserId == userId)
                        || (project.TeamId != null
                            && dbContext.TeamMemberships.Any(
                                membership => membership.TeamId == project.TeamId
                                    && membership.UserId == userId))),
                cancellationToken
            );
    }

    public async Task<bool> HasTasksAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .AnyAsync(
                task => task.ProjectId == projectId,
                cancellationToken
            );
    }

    public async Task UpdateAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        dbContext.Projects.Remove(project);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<TaskCurrentStatus, int>> GetTaskCountsByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.ProjectId == projectId)
            .GroupBy(task => task.Status)
            .Select(group => new
            {
                Status = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(
                item => item.Status,
                item => item.Count,
                cancellationToken);
    }
}