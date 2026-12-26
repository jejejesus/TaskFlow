using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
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
    }

    public async Task<IReadOnlyList<Project>> GetAllByUserIdAsync(
    Guid userId,
    CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AsNoTracking()
            .Include(project => project.Team)
            .Where(project => (project.TeamId == null
                    && project.UserId == userId)
                || (project.TeamId != null
                    && dbContext.TeamMemberships.Any(
                        membership => membership.TeamId == project.TeamId
                            && membership.UserId == userId)))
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
            .Where(project => project.TeamId == teamId)
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Project?> GetByIdAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .Include(project => project.Team)
            .FirstOrDefaultAsync(
                project => project.Id == projectId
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
            // Las subtareas no se cuentan, para no sumar dos veces el mismo trabajo.
            .Where(task => task.ProjectId == projectId && task.ParentTaskId == null)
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