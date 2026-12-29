using Microsoft.EntityFrameworkCore;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

/// <summary>El buscador de tareas que comparten las dependencias y los vínculos.</summary>
internal static class RelatedTaskSearch
{
    /// <summary>
    /// Otras tareas del mismo espacio, salvo <paramref name="excludedIds"/> y las de proyectos
    /// archivados o cerrados.
    /// </summary>
    public static async Task<IReadOnlyList<TaskItem>> SearchInSpaceAsync(
        this AppDbContext dbContext,
        TaskItem task,
        IQueryable<Guid> excludedIds,
        string? search,
        int limit,
        CancellationToken cancellationToken)
    {
        var taskId = task.Id;
        var spaceId = task.SpaceId;
        var candidates = dbContext.Tasks
            .AsNoTracking()
            .Include(item => item.Project)
            .Include(item => item.ProjectStatus)
            .Include(item => item.ParentTask)
            .Where(item => item.Id != taskId && !excludedIds.Contains(item.Id))
            .InActiveProjects();

        // Las mismas reglas que TaskItem.SpaceId.
        candidates = task.Project?.TeamId is not null
            ? candidates.Where(item => item.Project!.TeamId == spaceId)
            : candidates.Where(item => item.ProjectId == null
                ? (item.ParentTaskId == null ? item.UserId : item.ParentTask!.UserId) == spaceId
                : item.Project!.TeamId == null && item.Project.UserId == spaceId);

        if (search is not null)
        {
            var text = search.ToLowerInvariant();
            var identified = dbContext.FindTaskIdsByIdentifier(search);

            candidates = candidates.Where(item => item.Title.Value.ToLower().Contains(text)
                || identified.Contains(item.Id));
        }

        return await candidates
            .OrderBy(item => item.Status == TaskCurrentStatus.Done)
            .ThenByDescending(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
