using Microsoft.EntityFrameworkCore;
using Npgsql;
using Services.Application.DTOs.Tasks;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.Infrastructure.Persistence;
using System.ComponentModel.DataAnnotations;

namespace Services.Infrastructure.Repositories;

public sealed class TaskRepository(
    AppDbContext dbContext
) : ITaskRepository
{
    public async Task<T> RunExclusiveAsync<T>(
        IReadOnlyCollection<Guid> taskIds,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken);

        if (taskIds.Count > 0)
        {
            await LockTasksAsync(taskIds.ToArray(), cancellationToken);
        }

        var result = await action();

        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    private async Task LockTasksAsync(
        Guid[] ids,
        CancellationToken cancellationToken)
    {
        // Espera a que termine quien esté cambiando los estatus o las listas del proyecto, porque
        // eso también modifica sus tareas.
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            SELECT 1 FROM "Projects"
            WHERE "Id" IN (SELECT "ProjectId" FROM "Tasks" WHERE "Id" = ANY ({ids}))
            ORDER BY "Id"
            FOR SHARE
            """,
            cancellationToken);

        // Siempre en el mismo orden, para que dos personas no se bloqueen entre sí. Sin KEY, para
        // no detener a quien registra actividad de estas tareas.
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            SELECT 1 FROM "Tasks"
            WHERE "Id" = ANY ({ids}) OR "ParentTaskId" = ANY ({ids})
            ORDER BY "Id"
            FOR NO KEY UPDATE
            """,
            cancellationToken);
    }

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
            .AccessibleTo(dbContext, userId)
            .AsNoTracking()
            .WithDetails()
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
            .AccessibleTo(dbContext, userId)
            .WithDetails()
            .FirstOrDefaultAsync(
                task => task.Id == taskId,
                cancellationToken
            );
    }

    public async Task<TaskAccess?> GetAccessAsync(
        Guid taskId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var access = await dbContext.Tasks
            .AccessibleTo(dbContext, userId)
            .Where(task => task.Id == taskId)
            .Select(task => new
            {
                task.Title,
                task.ProjectId,
                TeamId = task.Project == null ? null : task.Project.TeamId,
                Role = dbContext.TeamMemberships
                    .Where(membership => membership.TeamId == task.Project!.TeamId
                        && membership.UserId == userId)
                    .Select(membership => (TeamRole?)membership.Role)
                    .FirstOrDefault(),
                ProjectStatus = task.Project == null
                    ? null
                    : (ProjectLifecycleStatus?)task.Project.Status
            })
            .FirstOrDefaultAsync(cancellationToken);

        return access is null
            ? null
            : new TaskAccess(
                userId,
                taskId,
                access.Title.Value,
                access.ProjectId,
                access.TeamId,
                access.Role,
                access.ProjectStatus);
    }

    public async Task<IReadOnlyList<TaskItem>> GetSubtasksAsync(
        Guid parentTaskId,
        bool includeTrash = false,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .IncludeTrash(includeTrash)
            .WithDetails()
            .Where(task => task.ParentTaskId == parentTaskId)
            .OrderBy(task => task.CreatedAt)
            .ThenBy(task => task.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, SubtaskCounts>> GetSubtaskCountsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Tasks
            .Where(task => task.ParentTaskId != null
                && taskIds.Contains(task.ParentTaskId.Value))
            .GroupBy(task => task.ParentTaskId!.Value)
            .Select(group => new
            {
                ParentTaskId = group.Key,
                Total = group.Count(),
                Completed = group.Count(task => task.Status == TaskCurrentStatus.Done)
            })
            .ToDictionaryAsync(
                item => item.ParentTaskId,
                item => new SubtaskCounts(item.Total, item.Completed),
                cancellationToken);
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

            // Si es el proyecto de la tarea principal, EF Core ya la relacionó con él.
            if (project.CurrentValue is null)
            {
                project.IsLoaded = false;
                await project.LoadAsync(cancellationToken);
            }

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
        // La base de datos elimina también sus subtareas.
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

    public async Task<ProjectLifecycleStatus?> LockProjectStatusAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var statuses = await dbContext.Database
            .SqlQuery<int>(
                $"""SELECT "Status" AS "Value" FROM "Projects" WHERE "Id" = {projectId} FOR SHARE""")
            .ToListAsync(cancellationToken);

        return statuses.Count == 0 ? null : (ProjectLifecycleStatus)statuses[0];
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
        Guid? taskProjectId,
        IReadOnlyCollection<TaskItem> tasks,
        CancellationToken cancellationToken)
    {
        var userIds = tasks
            .SelectMany(task => task.Assignees)
            .Select(assignee => assignee.UserId)
            .Distinct()
            .ToArray();
        var teamId = taskProjectId is Guid projectId
            ? await GetProjectTeamIdAsync(projectId, cancellationToken)
            : null;

        if (teamId is null || userIds.Length == 0)
        {
            return;
        }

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

    /// <summary>
    /// Numera las tareas nuevas en un proyecto. Una que ya estuvo en él recupera su número. El
    /// contador queda bloqueado hasta terminar la transacción, así que ningún número se repite.
    /// </summary>
    private async Task AssignNumbersAsync(CancellationToken cancellationToken)
    {
        // Primero la tarea principal y luego sus subtareas. Todas están en el mismo proyecto.
        var tasks = dbContext.ChangeTracker.Entries<TaskItem>()
            .Select(entry => entry.Entity)
            .Where(task => task.ProjectId is not null && task.Number is null)
            .OrderBy(task => task.ParentTaskId is not null)
            .ThenBy(task => task.CreatedAt)
            .ThenBy(task => task.Id)
            .ToList();

        if (tasks.Count == 0)
        {
            return;
        }

        var projectId = tasks[0].ProjectId!.Value;
        var taskIds = tasks.Select(task => task.Id).ToList();
        var previousNumbers = await dbContext.TaskNumbers
            .AsNoTracking()
            .Where(number => number.ProjectId == projectId && taskIds.Contains(number.TaskId))
            .ToDictionaryAsync(
                number => number.TaskId,
                number => number.Number,
                cancellationToken);
        var newTasks = new List<TaskItem>();

        foreach (var task in tasks)
        {
            if (previousNumbers.TryGetValue(task.Id, out var number))
            {
                task.SetNumber(number);
            }
            else
            {
                newTasks.Add(task);
            }
        }

        if (newTasks.Count == 0)
        {
            return;
        }

        var lastNumbers = await dbContext.Database
            .SqlQuery<int>(
                $"""
                UPDATE "ProjectTaskCounters"
                SET "LastNumber" = "LastNumber" + {newTasks.Count}
                WHERE "ProjectId" = {projectId}
                RETURNING "LastNumber" AS "Value"
                """)
            .ToListAsync(cancellationToken);

        if (lastNumbers.Count == 0)
        {
            throw new ValidationException(
                "El proyecto elegido ya no existe. Recarga la página.");
        }

        var nextNumber = lastNumbers[0] - newTasks.Count + 1;

        foreach (var task in newTasks)
        {
            task.SetNumber(nextNumber++);
            dbContext.TaskNumbers.Add(
                new TaskNumber(projectId, task.Number!.Value, task.Id));
        }
    }

    private async Task SaveTaskAsync(
        TaskItem task,
        CancellationToken cancellationToken)
    {
        // Dentro de RunExclusiveAsync ya hay una transacción.
        await using var transaction = dbContext.Database.CurrentTransaction is null
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var newAssigneeTaskIds = dbContext.ChangeTracker.Entries<TaskAssignee>()
            .Where(entry => entry.State == EntityState.Added)
            .Select(entry => entry.Entity.TaskId)
            .ToHashSet();

        // Las subtareas que se guardan junto con la tarea están en su mismo proyecto.
        var tasksToCheck = dbContext.ChangeTracker.Entries<TaskItem>()
            .Where(entry => entry.Property(item => item.ProjectId).IsModified
                || newAssigneeTaskIds.Contains(entry.Entity.Id))
            .Select(entry => entry.Entity)
            .ToList();

        await LockAssigneeMembershipsAsync(task.ProjectId, tasksToCheck, cancellationToken);

        try
        {
            // Al final, para que nadie espere otro bloqueo mientras tiene el del contador.
            await AssignNumbersAsync(cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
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

    private static IQueryable<TaskItem> FilterByHierarchy(
        IQueryable<TaskItem> tasks,
        TaskQueryRequest query)
    {
        if (query.WithoutProject)
        {
            tasks = tasks.Where(task => task.ProjectId == null);
        }

        return query.IncludeSubtasks
            ? tasks
            : tasks.Where(task => task.ParentTaskId == null);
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
        var tasks = dbContext.Tasks
            .AccessibleTo(dbContext, userId)
            .AsNoTracking()
            .InActiveProjects()
            .WithDetails();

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

        tasks = FilterByHierarchy(tasks, query);
        tasks = FilterByAssignee(tasks, query);
        tasks = FilterByList(tasks, query);

        // Búsqueda por título o identificador.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            var identified = dbContext.FindTaskIdsByIdentifier(search);

            tasks = tasks.Where(
                task => task.Title.Value.ToLower().Contains(search)
                    || identified.Contains(task.Id)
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
            .WithDetails()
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

        tasks = FilterByHierarchy(tasks, query);
        tasks = FilterByAssignee(tasks, query);
        tasks = FilterByList(tasks, query);

        // Búsqueda por título o identificador.
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            var identified = dbContext.FindTaskIdsByIdentifier(search);

            tasks = tasks.Where(
                task => task.Title.Value.Contains(search)
                    || identified.Contains(task.Id)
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

internal static class TaskQueryableExtensions
{
    /// <summary>
    /// Las tareas sin proyecto son de quien las creó, y sus subtareas también. Las demás dependen
    /// del proyecto.
    /// </summary>
    public static IQueryable<TaskItem> AccessibleTo(
        this IQueryable<TaskItem> tasks,
        AppDbContext dbContext,
        Guid userId)
    {
        return tasks.Where(task => (task.ProjectId == null
                && (task.ParentTaskId == null
                    ? task.UserId
                    : task.ParentTask!.UserId) == userId)
            || (task.ProjectId != null
                && task.Project!.TeamId == null
                && task.Project.UserId == userId)
            || (task.ProjectId != null
                && task.Project!.TeamId != null
                && dbContext.TeamMemberships.Any(
                    membership => membership.TeamId == task.Project!.TeamId
                        && membership.UserId == userId)));
    }

    /// <summary>
    /// Las que la persona puede modificar por su rol: las suyas y las de los equipos donde no es
    /// Viewer.
    /// </summary>
    public static IQueryable<TaskItem> EditableBy(
        this IQueryable<TaskItem> tasks,
        AppDbContext dbContext,
        Guid userId)
    {
        return tasks
            .AccessibleTo(dbContext, userId)
            .Where(task => task.Project!.TeamId == null
                || dbContext.TeamMemberships.Any(
                    membership => membership.TeamId == task.Project!.TeamId
                        && membership.UserId == userId
                        && membership.Role != TeamRole.Viewer));
    }

    /// <summary>Con true, también lo que está oculto por la papelera.</summary>
    public static IQueryable<T> IncludeTrash<T>(this IQueryable<T> items, bool includeTrash)
        where T : class
    {
        return includeTrash ? items.IgnoreQueryFilters() : items;
    }

    public static IQueryable<TaskItem> WithDetails(this IQueryable<TaskItem> tasks)
    {
        return tasks
            .Include(task => task.Project)
            .Include(task => task.ProjectStatus)
            .Include(task => task.List)
            .Include(task => task.ParentTask)
            .Include(task => task.Creator)
            .Include(task => task.Assignees)
            .ThenInclude(assignee => assignee.User);
    }

    /// <summary>Sin las de proyectos archivados o cerrados.</summary>
    public static IQueryable<TaskItem> InActiveProjects(this IQueryable<TaskItem> tasks)
    {
        return tasks.Where(task => task.ProjectId == null
            || task.Project!.Status == ProjectLifecycleStatus.Active);
    }

    /// <summary>La tarea con ese identificador, aunque ahora tenga otro.</summary>
    public static IQueryable<Guid> FindTaskIdsByIdentifier(this AppDbContext dbContext, string search)
    {
        var identifier = TaskIdentifier.Parse(search);

        return identifier is null
            ? dbContext.TaskNumbers.Where(_ => false).Select(number => number.TaskId)
            : dbContext.TaskNumbers
                .Where(number => number.Number == identifier.Number
                    && dbContext.ProjectKeys.Any(reserved => reserved.ProjectId == number.ProjectId
                        && reserved.Key == identifier.ProjectKey))
                .Select(number => number.TaskId);
    }
}
