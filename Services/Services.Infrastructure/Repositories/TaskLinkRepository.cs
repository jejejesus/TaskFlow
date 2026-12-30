using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;
using System.ComponentModel.DataAnnotations;

namespace Services.Infrastructure.Repositories;

public sealed class TaskLinkRepository(
    AppDbContext dbContext
) : ITaskLinkRepository
{
    public async Task<IReadOnlyList<TaskLink>> GetByTaskIdsAsync(
        IReadOnlyCollection<Guid> taskIds,
        bool includeTrash = false,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskLinks
            .IncludeTrash(includeTrash)
            .Include(link => link.Task!.Project)
            .Include(link => link.Task!.ProjectStatus)
            .Include(link => link.Task!.ParentTask)
            .Include(link => link.OtherTask!.Project)
            .Include(link => link.OtherTask!.ProjectStatus)
            .Include(link => link.OtherTask!.ParentTask)
            .Where(link => taskIds.Contains(link.TaskId)
                || taskIds.Contains(link.OtherTaskId))
            .OrderBy(link => link.CreatedAt)
            .ThenBy(link => link.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<IReadOnlyList<TaskItem>> SearchCandidatesAsync(
        TaskItem task,
        string? search,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var linked = dbContext.TaskLinks
            .Where(link => link.TaskId == task.Id || link.OtherTaskId == task.Id)
            .Select(link => link.TaskId == task.Id ? link.OtherTaskId : link.TaskId);

        return dbContext.SearchInSpaceAsync(task, linked, search, limit, cancellationToken);
    }

    public async Task AddAsync(
        TaskLink link,
        CancellationToken cancellationToken = default)
    {
        dbContext.TaskLinks.Add(link);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(
        IReadOnlyCollection<TaskLink> links,
        CancellationToken cancellationToken = default)
    {
        if (links.Count == 0)
        {
            return;
        }

        dbContext.TaskLinks.RemoveRange(links);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Alguien más lo quitó desde la otra tarea.
            throw new ValidationException(
                "Los vínculos cambiaron mientras los guardabas. Recarga la página.",
                exception);
        }
    }
}
