using Services.Application.DTOs;
using Services.Application.DTOs.Activity;
using Services.Application.DTOs.Tasks;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class TaskService(
    ITaskRepository taskRepository,
    ITeamRepository? teamRepository = null,
    IActivityService? activityService = null,
    IMentionService? mentionService = null,
    IAuditLogService? auditLogService = null
) : ITaskService
{
    public async Task<TaskResponse> CreateAsync(
        Guid userId,
        CreateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateUserId(userId);

        var title = TaskTitle.Create(request.Title);
        var description = CreateDescription(request.Description);

        ValidatePriority(request.Priority);

        var teamId = await ValidateProjectAsync(
            request.ProjectId,
            userId,
            cancellationToken
        );

        await EnsureCanContributeToTeamAsync(
            teamId,
            userId,
            cancellationToken
        );

        var statuses = await GetStatusesAsync(
            request.ProjectId,
            cancellationToken);
        var group = request.Status ?? TaskCurrentStatus.Todo;
        var status = ResolveStatus(statuses, request.StatusId, group);

        var task = TaskItem.Create(
            userId: userId,
            title: title,
            description: description,
            priority: request.Priority,
            dueDate: request.DueDate,
            projectId: request.ProjectId,
            projectStatus: status,
            group: group
        );

        await taskRepository.AddAsync(task, cancellationToken);

        await RecordActivityAsync(
            userId,
            ActivityEventType.TaskCreated,
            $"Creó la tarea '{task.Title.Value}'.",
            teamId,
            task.ProjectId,
            task.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.TaskCreated,
            "Task",
            $"Creó la tarea '{task.Title.Value}'.",
            task.Id,
            teamId,
            cancellationToken);

        await ProcessMentionsAsync(
            userId,
            task,
            teamId,
            cancellationToken);

        return MapToResponse(task);
    }

    public async Task<IReadOnlyList<TaskResponse>> GetAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var tasks = await taskRepository.GetAllByUserIdAsync(
            userId,
            cancellationToken
        );

        return tasks.Select(MapToResponse).ToList();
    }

    public async Task<TaskResponse> GetByIdAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, taskId);

        var task = await GetOwnedTaskAsync(
            userId,
            taskId,
            cancellationToken
        );

        return MapToResponse(task);
    }

    public async Task<TaskResponse> UpdateAsync(
        Guid userId,
        Guid taskId,
        UpdateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateIdentifiers(userId, taskId);

        var task = await GetOwnedTaskAsync(
            userId,
            taskId,
            cancellationToken
        );

        await EnsureCanModifyTaskAsync(
            task,
            userId,
            cancellationToken
        );

        var title = TaskTitle.Create(request.Title);
        var description = CreateDescription(request.Description);

        ValidatePriority(request.Priority);

        var teamId = await ValidateProjectAsync(
            request.ProjectId,
            userId,
            cancellationToken
        );

        await EnsureCanContributeToTeamAsync(
            teamId,
            userId,
            cancellationToken
        );

        var statuses = await GetStatusesAsync(
            request.ProjectId,
            cancellationToken);
        var group = request.Status ?? task.Status;
        var status = request.StatusId is null && request.Status is null
            ? FindEquivalentStatus(statuses, task)
            : ResolveStatus(statuses, request.StatusId, group, task.StatusId);

        task.UpdateDetails(
            title,
            description,
            request.Priority,
            request.DueDate
        );

        var previousStatusId = task.StatusId;
        var previousGroup = task.Status;

        task.AssignToProject(request.ProjectId, status);

        SetStatus(task, status, group);

        await taskRepository.UpdateAsync(task, cancellationToken);

        // AssignToProject solo cambia el identificador; el teamId ya se
        // resolvió a partir del proyecto destino.
        var teamIdAfterUpdate = teamId;

        await RecordActivityAsync(
            userId,
            ActivityEventType.TaskUpdated,
            $"Actualizó la tarea '{task.Title.Value}'.",
            teamIdAfterUpdate,
            task.ProjectId,
            task.Id,
            cancellationToken);

        if (task.StatusId != previousStatusId || task.Status != previousGroup)
        {
            await RecordActivityAsync(
                userId,
                ActivityEventType.TaskStatusChanged,
                DescribeStatusChange(task),
                teamIdAfterUpdate,
                task.ProjectId,
                task.Id,
                cancellationToken);
        }

        await RecordAuditAsync(
            userId,
            AuditAction.TaskUpdated,
            "Task",
            $"Actualizó la tarea '{task.Title.Value}'.",
            task.Id,
            teamIdAfterUpdate,
            cancellationToken);

        await ProcessMentionsAsync(
            userId,
            task,
            teamIdAfterUpdate,
            cancellationToken);

        return MapToResponse(task);
    }

    public async Task<TaskResponse> ChangeStatusAsync(
        Guid userId,
        Guid taskId,
        ChangeTaskStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateIdentifiers(userId, taskId);

        var task = await GetOwnedTaskAsync(
            userId,
            taskId,
            cancellationToken
        );

        await EnsureCanModifyTaskAsync(
            task,
            userId,
            cancellationToken
        );

        if (request.Status is null == request.StatusId is null)
        {
            throw new ValidationException(
                "Indica el estatus del proyecto o su grupo, pero no ambos.");
        }

        var statuses = await GetStatusesAsync(
            task.ProjectId,
            cancellationToken);
        var group = request.Status ?? task.Status;

        SetStatus(
            task,
            ResolveStatus(statuses, request.StatusId, group, task.StatusId),
            group);

        await taskRepository.UpdateAsync(task, cancellationToken);

        var teamIdAfterStatusChange = task.Project?.TeamId;

        await RecordActivityAsync(
            userId,
            ActivityEventType.TaskStatusChanged,
            DescribeStatusChange(task),
            teamIdAfterStatusChange,
            task.ProjectId,
            task.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.TaskUpdated,
            "Task",
            DescribeStatusChange(task),
            task.Id,
            teamIdAfterStatusChange,
            cancellationToken);

        return MapToResponse(task);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, taskId);

        var task = await GetOwnedTaskAsync(
            userId,
            taskId,
            cancellationToken
        );

        await EnsureCanModifyTaskAsync(
            task,
            userId,
            cancellationToken
        );

        var teamIdForDelete = task.Project?.TeamId;

        await RecordActivityAsync(
            userId,
            ActivityEventType.TaskDeleted,
            $"Eliminó la tarea '{task.Title.Value}'.",
            teamIdForDelete,
            task.ProjectId,
            task.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.TaskDeleted,
            "Task",
            $"Eliminó la tarea '{task.Title.Value}'.",
            task.Id,
            teamIdForDelete,
            cancellationToken);

        await taskRepository.DeleteAsync(task, cancellationToken);
    }

    public async Task<PagedResponse<TaskResponse>> GetAllAsync(
        Guid userId,
        TaskQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        ValidateUserId(userId);

        var normalizedQuery = ValidateAndNormalizeQuery(query);

        var (items, totalCount) = await taskRepository.GetPagedByUserIdAsync(
                userId,
                normalizedQuery,
                cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)query.PageSize
        );

        return new PagedResponse<TaskResponse>(
            Items: items.Select(MapToResponse).ToList(),
            Page: query.Page,
            PageSize: query.PageSize,
            TotalCount: totalCount,
            TotalPages: totalPages
        );
    }

    public async Task<PagedResponse<TaskResponse>> GetByProjectIdAsync(
    Guid userId,
    Guid projectId,
    TaskQueryRequest query,
    CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        if (projectId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del proyecto no es válido.");
        }

        var normalizedQuery = ValidateAndNormalizeQuery(query);

        var projectExists = await taskRepository.ProjectExistsAsync(
            projectId,
            userId,
            cancellationToken);

        if (!projectExists)
        {
            throw new KeyNotFoundException(
                "El proyecto no existe o no pertenece al usuario.");
        }

        var (items, totalCount) =
            await taskRepository.GetPagedByProjectIdAsync(
                projectId,
                userId,
                normalizedQuery,
                cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)normalizedQuery.PageSize);

        return new PagedResponse<TaskResponse>(
            Items: items.Select(MapToResponse).ToList(),
            Page: normalizedQuery.Page,
            PageSize: normalizedQuery.PageSize,
            TotalCount: totalCount,
            TotalPages: totalPages);
    }

    private async Task<TaskItem> GetOwnedTaskAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var task = await taskRepository.GetByIdAsync(
            taskId,
            userId,
            cancellationToken
        );

        return task ?? throw new KeyNotFoundException(
            "La tarea no existe."
        );
    }

    private async Task<Guid?> ValidateProjectAsync(
    Guid? projectId,
    Guid userId,
    CancellationToken cancellationToken)
    {
        if (!projectId.HasValue)
            return null;

        if (projectId.Value == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del proyecto no es válido.");
        }

        var exists = await taskRepository.ProjectExistsAsync(
            projectId.Value,
            userId,
            cancellationToken);

        if (!exists)
        {
            throw new KeyNotFoundException(
                "El proyecto no existe o no pertenece al usuario.");
        }

        return await taskRepository.GetProjectTeamIdAsync(
            projectId.Value,
            cancellationToken);
    }

    /// <summary>Sin proyecto no hay estatus configurables, solo los tres grupos.</summary>
    private async Task<IReadOnlyList<ProjectStatus>?> GetStatusesAsync(
        Guid? projectId,
        CancellationToken cancellationToken)
    {
        return projectId is Guid id
            ? await taskRepository.GetProjectStatusesAsync(id, cancellationToken)
            : null;
    }

    /// <summary>
    /// Busca el estatus por su identificador o, sin él, por su grupo. Devuelve null si la tarea
    /// no tiene proyecto. Si <paramref name="currentStatusId"/> ya es del grupo, se conserva.
    /// </summary>
    private static ProjectStatus? ResolveStatus(
        IReadOnlyList<ProjectStatus>? statuses,
        Guid? statusId,
        TaskCurrentStatus group,
        Guid? currentStatusId = null)
    {
        if (!Enum.IsDefined(group))
        {
            throw new ValidationException(
                "El grupo de estatus indicado no es válido.");
        }

        if (statusId is not null)
        {
            return statuses?.FirstOrDefault(status => status.Id == statusId)
                ?? throw new ValidationException(
                    "El estatus no pertenece al proyecto de la tarea.");
        }

        if (statuses is null)
        {
            return null;
        }

        var candidates = statuses
            .Where(status => status.Group == group)
            .ToList();

        return candidates.FirstOrDefault(status => status.Id == currentStatusId)
            ?? candidates.FirstOrDefault()
            ?? throw new ValidationException(
                "El proyecto de la tarea no tiene estatus en ese grupo.");
    }

    /// <summary>
    /// Conserva el estatus si la tarea sigue en su proyecto. Si cambia, usa el del mismo grupo y
    /// nombre, luego el primero del grupo y, si el grupo está vacío, el primero pendiente.
    /// </summary>
    private static ProjectStatus? FindEquivalentStatus(
        IReadOnlyList<ProjectStatus>? statuses,
        TaskItem task)
    {
        if (statuses is null)
        {
            return null;
        }

        var name = ProjectStatus.NormalizeName(GetStatusName(task));
        var candidates = statuses
            .Where(status => status.Group == task.Status)
            .ToList();

        return candidates.FirstOrDefault(status => status.Id == task.StatusId)
            ?? candidates.FirstOrDefault(status => status.NormalizedName == name)
            ?? candidates.FirstOrDefault()
            ?? ResolveStatus(statuses, null, TaskCurrentStatus.Todo);
    }

    private static void SetStatus(
        TaskItem task,
        ProjectStatus? status,
        TaskCurrentStatus group)
    {
        if (status is null)
        {
            task.ChangeStatus(group);
        }
        else
        {
            task.ChangeStatus(status);
        }
    }

    private static string GetStatusName(TaskItem task)
    {
        return task.ProjectStatus?.Name
            ?? ProjectStatus.DefaultName(task.Status);
    }

    private static string DescribeStatusChange(TaskItem task)
    {
        return $"Cambió el estado de la tarea '{task.Title.Value}' a '{GetStatusName(task)}'.";
    }

    private async Task EnsureCanContributeToTeamAsync(
        Guid? teamId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (!teamId.HasValue)
        {
            return;
        }

        if (teamRepository is null)
        {
            return;
        }

        var membership = await teamRepository.GetMembershipAsync(
            teamId.Value,
            userId,
            cancellationToken);

        if (membership is null)
        {
            throw new ForbiddenException(
                "No perteneces al equipo de este proyecto.");
        }

        if (membership.Role == TeamRole.Viewer)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden modificar tareas.");
        }
    }

    private async Task EnsureCanModifyTaskAsync(
        TaskItem task,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (task.Project?.TeamId is not Guid teamId)
        {
            if (task.UserId != userId)
            {
                throw new KeyNotFoundException("La tarea no existe.");
            }

            return;
        }

        if (teamRepository is null)
        {
            return;
        }

        var membership = await teamRepository.GetMembershipAsync(
            teamId,
            userId,
            cancellationToken);

        if (membership is null)
        {
            throw new ForbiddenException(
                "No perteneces al equipo de este proyecto.");
        }

        if (membership.Role == TeamRole.Viewer)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden modificar tareas.");
        }
    }

    private static TaskDescription? CreateDescription(string? description)
    {
        return string.IsNullOrWhiteSpace(description)
            ? null
            : TaskDescription.Create(description);
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido."
            );
        }
    }

    private static void ValidateIdentifiers(Guid userId, Guid taskId)
    {
        ValidateUserId(userId);

        if (taskId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador de la tarea no es válido."
            );
        }
    }

    private static void ValidatePriority(
        TaskPriority priority)
    {
        if (!Enum.IsDefined(priority))
        {
            throw new ValidationException(
                "La prioridad indicada no es válida."
            );
        }
    }

    private static TaskQueryRequest ValidateAndNormalizeQuery(
    TaskQueryRequest query)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            throw new ValidationException(
                "La página debe ser mayor o igual a 1.");
        }

        if (query.PageSize < 1 || query.PageSize > 100)
        {
            throw new ValidationException(
                "El tamaño de página debe estar entre 1 y 100.");
        }

        if (!string.IsNullOrWhiteSpace(query.Search)
            && query.Search.Trim().Length > 200)
        {
            throw new ValidationException(
                "La búsqueda no puede superar los 200 caracteres.");
        }

        if (query.Status.HasValue
            && !Enum.IsDefined(query.Status.Value))
        {
            throw new ValidationException(
                "El grupo de estatus indicado no es válido.");
        }

        if (query.Priority.HasValue
            && !Enum.IsDefined(query.Priority.Value))
        {
            throw new ValidationException(
                "La prioridad indicada no es válida.");
        }

        var sortBy = query.SortBy?.Trim().ToLowerInvariant();

        var allowedSortFields = new[]
        {
            "createdat",
            "title",
            "duedate",
            "priority",
            "status"
        };

        if (string.IsNullOrWhiteSpace(sortBy)
            || !allowedSortFields.Contains(sortBy))
        {
            throw new ValidationException(
                "El campo de ordenamiento no es válido.");
        }

        var sortDirection = query.SortDirection?
            .Trim()
            .ToLowerInvariant();

        if (sortDirection is not ("asc" or "desc"))
        {
            throw new ValidationException(
                "La dirección debe ser 'asc' o 'desc'.");
        }

        return query with
        {
            Search = string.IsNullOrWhiteSpace(query.Search)
                ? null
                : query.Search.Trim(),

            SortBy = sortBy,
            SortDirection = sortDirection
        };
    }

    private async Task RecordActivityAsync(
        Guid userId,
        ActivityEventType type,
        string message,
        Guid? teamId,
        Guid? projectId,
        Guid? taskId,
        CancellationToken cancellationToken)
    {
        if (activityService is null)
        {
            return;
        }

        await activityService.RecordAsync(
            new ActivityEventRequest(
                ActorUserId: userId,
                Type: type,
                Message: message,
                TeamId: teamId,
                ProjectId: projectId,
                TaskId: taskId),
            cancellationToken);
    }

    private async Task RecordAuditAsync(
        Guid userId,
        AuditAction action,
        string entityType,
        string description,
        Guid? entityId,
        Guid? teamId,
        CancellationToken cancellationToken)
    {
        if (auditLogService is null)
        {
            return;
        }

        await auditLogService.RecordAsync(
            userId,
            action,
            entityType,
            description,
            entityId,
            teamId,
            cancellationToken: cancellationToken);
    }

    private async Task ProcessMentionsAsync(
        Guid userId,
        TaskItem task,
        Guid? teamId,
        CancellationToken cancellationToken)
    {
        if (mentionService is null || !teamId.HasValue)
        {
            return;
        }

        var text = task.Description is null
            ? task.Title.Value
            : $"{task.Title.Value}\n{task.Description.Value}";

        await mentionService.ProcessMentionsAsync(
            userId,
            task.Id,
            task.Title.Value,
            teamId,
            text,
            cancellationToken);
    }

    private static TaskResponse MapToResponse(TaskItem task)
    {
        return new TaskResponse(
            Id: task.Id,
            Title: task.Title.Value,
            Description: task.Description?.Value,
            Status: task.Status,
            StatusId: task.StatusId,
            StatusName: GetStatusName(task),
            StatusColor: task.ProjectStatus?.Color
                ?? ProjectStatus.DefaultColor(task.Status),
            Priority: task.Priority,
            DueDate: task.DueDate,
            ProjectId: task.ProjectId,
            ProjectName: task.Project?.Name.Value,
            ProjectColor: task.Project?.Color,
            CreatedById: task.UserId,
            CreatedByName: task.Creator?.FullName?.FullName
                ?? task.Creator?.Email.Value,
            CreatedAt: task.CreatedAt,
            UpdatedAt: task.UpdatedAt
        );
    }
}
