using Microsoft.EntityFrameworkCore;
using Npgsql;
using Services.Application.DTOs.Tasks;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Infrastructure.Persistence;
using System.ComponentModel.DataAnnotations;

namespace Services.Infrastructure.Repositories;

public sealed class TaskRepository(
    AppDbContext dbContext
) : ITaskRepository
{
    public async Task AddAsync(
        TaskItem task,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Tasks.AddAsync(task, cancellationToken);

        await SaveTaskAsync(task, cancellationToken);
        await dbContext.Entry(task)
            .Reference(item => item.Project)
            .LoadAsync(cancellationToken);
        await dbContext.Entry(task)
            .Reference(item => item.Creator)
            .LoadAsync(cancellationToken);
        await LoadAssignedUsersAsync(task, cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> GetAllByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .AsNoTracking()
            .Include(task => task.Project)
            .Include(task => task.ProjectStatus)
            .Include(task => task.List)
            .Include(task => task.Creator)
            .Include(task => task.Assignees)
            .ThenInclude(assignee => assignee.User)
            .Where(task => (task.ProjectId == null
                    && task.UserId == userId)
                || (task.ProjectId != null
                    && task.Project!.TeamId == null
                    && task.Project.UserId == userId)
                || (task.ProjectId != null
                    && task.Project!.TeamId != null
                    && dbContext.TeamMemberships.Any(
                        membership => membership.TeamId == task.Project!.TeamId
                            && membership.UserId == userId)))
            .OrderBy(task => task.DueDate == null)
            .ThenBy(task => task.DueDate)
            .ThenByDescending(task => task.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<TaskItem?> GetByIdAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .Include(task => task.Project)
            .Include(task => task.ProjectStatus)
            .Include(task => task.List)
            .Include(task => task.Creator)
            .Include(task => task.Assignees)
            .ThenInclude(assignee => assignee.User)
            .FirstOrDefaultAsync(
                task => task.Id == taskId
                    && ((task.ProjectId == null
                            && task.UserId == userId)
                        || (task.ProjectId != null
                            && task.Project!.TeamId == null
                            && task.Project.UserId == userId)
                        || (task.ProjectId != null
                            && task.Project!.TeamId != null
                            && dbContext.TeamMemberships.Any(
                                membership => membership.TeamId == task.Project!.TeamId
                                    && membership.UserId == userId))),
                cancellationToken
            );
    }

    public async Task UpdateAsync(
        TaskItem task,
        CancellationToken cancellationToken = default)
    {
        var projectChanged = dbContext.Entry(task)
            .Property(item => item.ProjectId).OriginalValue != task.ProjectId;

        if (projectChanged)
        {
            var project = dbContext.Entry(task).Reference(item => item.Project);
            project.IsLoaded = false;
            await project.LoadAsync(cancellationToken);

            // Se guarda aunque ya fuera null, por si alguien acaba de elegir una lista del
            // proyecto anterior.
            dbContext.Entry(task).Property(item => item.ListId).IsModified = true;
        }

        await SaveTaskAsync(task, cancellationToken);
        await LoadAssignedUsersAsync(task, cancellationToken);
    }

    public async Task DeleteAsync(
        TaskItem task,
        CancellationToken cancellationToken = default)
    {
        dbContext.Tasks.Remove(task);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Alguien más la eliminó o la movió de proyecto.
            throw new ValidationException(
                "La tarea cambió mientras la eliminabas. Recarga la página.",
                exception);
        }
    }

    public async Task<bool> ProjectExistsAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AnyAsync(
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

    public async Task<Guid?> GetProjectTeamIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .Where(project => project.Id == projectId)
            .Select(project => project.TeamId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectStatus>> GetProjectStatusesAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectStatuses
            .Where(status => status.ProjectId == projectId)
            .OrderBy(status => status.Group)
            .ThenBy(status => status.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProjectList?> GetProjectListAsync(
        Guid projectId,
        Guid listId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProjectLists
            .FirstOrDefaultAsync(
                list => list.Id == listId && list.ProjectId == projectId,
                cancellationToken);
    }

    private async Task LoadAssignedUsersAsync(
        TaskItem task,
        CancellationToken cancellationToken)
    {
        var userIds = task.Assignees
            .Where(assignee => assignee.User is null)
            .Select(assignee => assignee.UserId)
            .ToList();

        if (userIds.Count > 0)
        {
            // EF Core los relaciona con sus asignaciones.
            await dbContext.Users
                .Where(user => userIds.Contains(user.Id))
                .LoadAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Bloquea las membresías de los responsables hasta guardar la tarea, para que nadie salga del
    /// equipo ni pase a Viewer mientras tanto y quede asignado sin tener acceso.
    /// </summary>
    private async Task LockAssigneeMembershipsAsync(
        TaskItem task,
        CancellationToken cancellationToken)
    {
        var teamId = task.ProjectId is Guid projectId
            ? await GetProjectTeamIdAsync(projectId, cancellationToken)
            : null;

        if (teamId is null || task.Assignees.Count == 0)
        {
            return;
        }

        var userIds = task.Assignees
            .Select(assignee => assignee.UserId)
            .ToArray();
        var viewer = (int)TeamRole.Viewer;

        var memberships = await dbContext.TeamMemberships
            .FromSql(
                $"""
                SELECT * FROM "TeamMemberships"
                WHERE "TeamId" = {teamId} AND "UserId" = ANY ({userIds}) AND "Role" <> {viewer}
                ORDER BY "Id"
                FOR SHARE
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (memberships.Count != userIds.Length)
        {
            throw new ValidationException(
                "Una de las personas asignadas ya no puede tener tareas en el equipo. Recarga la página.");
        }
    }

    private async Task SaveTaskAsync(
        TaskItem task,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        var assigneesMayChange = dbContext.Entry(task)
                .Property(item => item.ProjectId).IsModified
            || dbContext.ChangeTracker.Entries<TaskAssignee>()
                .Any(entry => entry.State == EntityState.Added);

        if (assigneesMayChange)
        {
            await LockAssigneeMembershipsAsync(task, cancellationToken);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception is DbUpdateConcurrencyException
            || exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "PK_TaskAssignees"
            })
        {
            // Alguien más quitó o agregó al mismo responsable, o eliminó la tarea.
            throw new ValidationException(
                "La tarea cambió mientras la guardabas. Recarga la página.",
                exception);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.ForeignKeyViolation,
                ConstraintName: "FK_Tasks_ProjectStatuses_StatusId"
            })
        {
            // Un administrador eliminó el estatus mientras se guardaba la tarea.
            throw new ValidationException(
                "El estatus elegido ya no existe. Recarga la página.",
                exception);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.ForeignKeyViolation,
                ConstraintName: "FK_Tasks_ProjectLists_ListId"
            })
        {
            // Alguien eliminó la lista mientras se guardaba la tarea.
            throw new ValidationException(
                "La lista elegida ya no existe. Recarga la página.",
                exception);
        }
    }

    private static IQueryable<TaskItem> FilterByAssignee(
        IQueryable<TaskItem> tasks,
        TaskQueryRequest query)
    {
        if (query.Unassigned)
        {
            return tasks.Where(task => !task.Assignees.Any());
        }

        return query.AssigneeId is Guid userId
            ? tasks.Where(task => task.Assignees.Any(
                assignee => assignee.UserId == userId))
            : tasks;
    }

    private static IQueryable<TaskItem> FilterByList(
        IQueryable<TaskItem> tasks,
        TaskQueryRequest query)
    {
        if (query.WithoutList)
        {
            return tasks.Where(task => task.ListId == null);
        }

        return query.ListId is Guid listId
            ? tasks.Where(task => task.ListId == listId)
            : tasks;
    }

    public async Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedByUserIdAsync(
        Guid userId,
        TaskQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TaskItem> tasks = dbContext.Tasks
            .AsNoTracking()
            .Include(task => task.Project)
            .Include(task => task.ProjectStatus)
            .Include(task => task.List)
            .Include(task => task.Creator)
            .Include(task => task.Assignees)
            .ThenInclude(assignee => assignee.User)
            .Where(task => (task.ProjectId == null
                    && task.UserId == userId)
                || (task.ProjectId != null
                    && task.Project!.TeamId == null
                    && task.Project.UserId == userId)
                || (task.ProjectId != null
                    && task.Project!.TeamId != null
                    && dbContext.TeamMemberships.Any(
                        membership => membership.TeamId == task.Project!.TeamId
                            && membership.UserId == userId)));

        // Filtro por grupo.
        if (query.Status.HasValue)
        {
            tasks = tasks.Where(
                task => task.Status == query.Status.Value
            );
        }

        // Filtro por estatus del proyecto.
        if (query.StatusId.HasValue)
        {
            tasks = tasks.Where(
                task => task.StatusId == query.StatusId.Value
            );
        }

        // Filtro por prioridad.
        if (query.Priority.HasValue)
        {
            tasks = tasks.Where(
                task => task.Priority == query.Priority.Value
            );
        }

        tasks = FilterByAssignee(tasks, query);
        tasks = FilterByList(tasks, query);

        // Búsqueda por título.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();

            tasks = tasks.Where(
                task => task.Title.Value.ToLower().Contains(search)
            );
        }

        // Total de coincidencias antes de paginar.
        var totalCount = await tasks.CountAsync(cancellationToken);

        // Ordenamiento.
        tasks = query.SortBy.ToLowerInvariant() switch
        {
            "title" => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.Title.Value)
                : tasks.OrderByDescending(task => task.Title.Value),

            "duedate" => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.DueDate == null)
                    .ThenBy(task => task.DueDate)
                : tasks.OrderBy(task => task.DueDate == null)
                    .ThenByDescending(task => task.DueDate),

            "priority" => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.Priority)
                : tasks.OrderByDescending(task => task.Priority),

            "status" => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.Status)
                    .ThenBy(task => task.ProjectStatus!.Position)
                : tasks.OrderByDescending(task => task.Status)
                    .ThenByDescending(task => task.ProjectStatus!.Position),

            _ => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.CreatedAt)
                : tasks.OrderByDescending(task => task.CreatedAt)
        };

        // Desempate para conseguir una paginación más estable.
        tasks = ((IOrderedQueryable<TaskItem>)tasks)
            .ThenBy(task => task.Id);

        var items = await tasks
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> GetPagedByProjectIdAsync(
        Guid projectId,
        Guid userId,
        TaskQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<TaskItem> tasks = dbContext.Tasks
            .AsNoTracking()
            .Include(task => task.Project)
            .Include(task => task.ProjectStatus)
            .Include(task => task.List)
            .Include(task => task.Creator)
            .Include(task => task.Assignees)
            .ThenInclude(assignee => assignee.User)
            .Where(task => task.ProjectId == projectId);

        // Filtro por grupo.
        if (query.Status.HasValue)
        {
            tasks = tasks.Where(
                task => task.Status == query.Status.Value
            );
        }

        // Filtro por estatus del proyecto.
        if (query.StatusId.HasValue)
        {
            tasks = tasks.Where(
                task => task.StatusId == query.StatusId.Value
            );
        }

        // Filtro por prioridad.
        if (query.Priority.HasValue)
        {
            tasks = tasks.Where(
                task => task.Priority == query.Priority.Value
            );
        }

        tasks = FilterByAssignee(tasks, query);
        tasks = FilterByList(tasks, query);

        // Búsqueda por título.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();

            tasks = tasks.Where(
                task => task.Title.Value.Contains(search)
            );
        }

        // Total de coincidencias antes de paginar.
        var totalCount = await tasks.CountAsync(cancellationToken);

        // Ordenamiento.
        tasks = query.SortBy.ToLowerInvariant() switch
        {
            "title" => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.Title.Value)
                : tasks.OrderByDescending(task => task.Title.Value),

            "duedate" => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.DueDate == null)
                    .ThenBy(task => task.DueDate)
                : tasks.OrderBy(task => task.DueDate == null)
                    .ThenByDescending(task => task.DueDate),

            "priority" => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.Priority)
                : tasks.OrderByDescending(task => task.Priority),

            "status" => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.Status)
                    .ThenBy(task => task.ProjectStatus!.Position)
                : tasks.OrderByDescending(task => task.Status)
                    .ThenByDescending(task => task.ProjectStatus!.Position),

            _ => query.SortDirection == "asc"
                ? tasks.OrderBy(task => task.CreatedAt)
                : tasks.OrderByDescending(task => task.CreatedAt)
        };

        // Desempate para conseguir una paginación más estable.
        tasks = ((IOrderedQueryable<TaskItem>)tasks)
            .ThenBy(task => task.Id);

        var items = await tasks
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
