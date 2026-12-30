using Services.Application.DTOs;
using Services.Application.DTOs.Activity;
using Services.Application.DTOs.Checklists;
using Services.Application.DTOs.CustomFields;
using Services.Application.DTOs.Followers;
using Services.Application.DTOs.Realtime;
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
    IAuditLogService? auditLogService = null,
    ITaskFollowerService? followerService = null,
    ITaskNotificationService? notificationService = null,
    IRealtimeNotifier? realtimeNotifier = null,
    ITaskHistoryRepository? historyRepository = null,
    ITaskDependencyRepository? dependencyRepository = null,
    ITaskLinkRepository? linkRepository = null,
    ITaskChecklistRepository? checklistRepository = null,
    ITaskCustomFieldService? customFieldService = null
) : ITaskService
{
    public const int MaxSubtasksPerTask = 100;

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

        var (task, teamId) = await taskRepository.RunExclusiveAsync(
            GetTaskIds(request.ParentTaskId),
            () => SaveNewAsync(userId, request, title, description, cancellationToken),
            cancellationToken);

        notificationService?.Deliver();
        await NotifyChangedAsync(userId, task.Id, GetLocation(task, teamId));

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

        await RecordAssigneeChangesAsync(
            userId,
            task,
            previous: [],
            teamId,
            cancellationToken);

        await ProcessMentionsAsync(
            userId,
            task,
            previousAssignees: [],
            teamId,
            cancellationToken);

        return await MapToResponseAsync(task, cancellationToken);
    }

    private async Task<(TaskItem Task, Guid? TeamId)> SaveNewAsync(
        Guid userId,
        CreateTaskRequest request,
        TaskTitle title,
        TaskDescription? description,
        CancellationToken cancellationToken)
    {
        var parent = await ResolveParentAsync(
            userId,
            request.ParentTaskId,
            cancellationToken);
        var (projectId, listId) = ResolveLocation(
            parent,
            request.ProjectId,
            request.ListId);

        var teamId = await ValidateProjectAsync(
            projectId,
            userId,
            cancellationToken
        );

        await EnsureCanContributeToTeamAsync(
            teamId,
            userId,
            cancellationToken
        );

        if (parent is not null)
        {
            await EnsureHasRoomForSubtaskAsync(parent.Id, cancellationToken);
        }

        var statuses = await GetStatusesAsync(
            projectId,
            cancellationToken);
        var group = request.Status ?? TaskCurrentStatus.Todo;
        var status = ResolveStatus(statuses, request.StatusId, group);
        var list = await ResolveListAsync(
            projectId,
            listId,
            cancellationToken);

        var task = TaskItem.Create(
            userId: userId,
            title: title,
            description: description,
            priority: request.Priority,
            dueDate: request.DueDate,
            projectId: projectId,
            projectStatus: status,
            group: group
        );

        task.SetList(list);
        task.SetParent(parent);

        task.SetAssignees(await ResolveAssigneesAsync(
            request.AssigneeIds,
            currentIds: [],
            teamId,
            ownerId: userId,
            cancellationToken));

        await taskRepository.AddAsync(task, cancellationToken);

        await SaveCustomFieldsAsync(
            new SaveCustomFields(
                task,
                teamId,
                OwnerId: projectId is null ? task.OwnerId : userId,
                request.CustomFields,
                ProjectChanged: true,
                Subtasks: []),
            cancellationToken);

        await AddFollowersAsync(
            teamId,
            [
                new NewFollower(task.Id, userId, FollowReasons.Creator),
                .. GetNewAssignees(task, previousIds: [])
            ],
            cancellationToken);

        await NotifyAssignedAsync(
            userId,
            task,
            previousAssignees: [],
            teamId,
            cancellationToken);

        return (task, teamId);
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

        return await MapToResponseAsync(tasks, cancellationToken);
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

        return await MapToResponseAsync(task, cancellationToken);
    }

    public async Task<IReadOnlyList<TaskResponse>> GetSubtasksAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, taskId);

        // El acceso a las subtareas es el mismo que a su tarea principal.
        await GetOwnedTaskAsync(userId, taskId, cancellationToken);

        var subtasks = await taskRepository.GetSubtasksAsync(
            taskId,
            cancellationToken);

        return await MapToResponseAsync(subtasks, cancellationToken);
    }

    public async Task<TaskResponse> UpdateAsync(
        Guid userId,
        Guid taskId,
        UpdateTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateIdentifiers(userId, taskId);

        var (task, teamId, statusChanged, previousAssignees, previousLocation, relatedTasks) =
            await taskRepository.RunExclusiveAsync(
                GetTaskIds(taskId, request.ParentTaskId),
                () => SaveChangesAsync(userId, taskId, request, cancellationToken),
                cancellationToken);

        notificationService?.Deliver();

        var location = GetLocation(task, teamId);
        await NotifyChangedAsync(userId, task.Id, location);

        if (previousLocation != location)
        {
            // También cambia lo que ven quienes estaban en el proyecto o la tarea principal de antes.
            await NotifyChangedAsync(userId, task.Id, previousLocation);
        }

        await NotifyChangedAsync(userId, relatedTasks);

        await RecordActivityAsync(
            userId,
            ActivityEventType.TaskUpdated,
            $"Actualizó la tarea '{task.Title.Value}'.",
            teamId,
            task.ProjectId,
            task.Id,
            cancellationToken);

        if (statusChanged)
        {
            await RecordActivityAsync(
                userId,
                ActivityEventType.TaskStatusChanged,
                DescribeStatusChange(task),
                teamId,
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
            teamId,
            cancellationToken);

        await RecordAssigneeChangesAsync(
            userId,
            task,
            previousAssignees,
            teamId,
            cancellationToken);

        await ProcessMentionsAsync(
            userId,
            task,
            previousAssignees,
            teamId,
            cancellationToken);

        return await MapToResponseAsync(task, cancellationToken);
    }

    private async Task<UpdatedTask> SaveChangesAsync(
        Guid userId,
        Guid taskId,
        UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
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

        var parent = await ResolveParentAsync(
            userId,
            request.ParentTaskId,
            cancellationToken);
        var (projectId, listId) = ResolveLocation(
            parent,
            request.ProjectId,
            request.ListId);

        var teamId = await ValidateProjectAsync(
            projectId,
            userId,
            cancellationToken
        );

        await EnsureCanContributeToTeamAsync(
            teamId,
            userId,
            cancellationToken
        );

        var subtasks = await taskRepository.GetSubtasksAsync(
            taskId,
            cancellationToken);

        if (parent is not null && parent.Id != task.ParentTaskId)
        {
            if (parent.Id == taskId)
            {
                throw new ValidationException(
                    "Una tarea no puede ser subtarea de sí misma.");
            }

            if (subtasks.Count > 0)
            {
                throw new ValidationException(
                    "Una tarea con subtareas no se puede convertir en subtarea.");
            }

            await EnsureHasRoomForSubtaskAsync(parent.Id, cancellationToken);
        }

        var statuses = await GetStatusesAsync(
            projectId,
            cancellationToken);
        var group = request.Status ?? task.Status;
        var status = request.StatusId is null && request.Status is null
            ? FindEquivalentStatus(statuses, task)
            : ResolveStatus(statuses, request.StatusId, group, task.StatusId);

        var list = await ResolveListAsync(
            projectId,
            listId,
            cancellationToken);

        var previousAssignees = task.Assignees.ToList();
        var snapshots = subtasks.Prepend(task).ToDictionary(item => item, TaskSnapshot.Of);
        var previousTitle = task.Title;
        var previousSpaceId = task.SpaceId;
        var previousLocation = GetLocation(task, task.Project?.TeamId);
        // Un proyecto personal solo lo ve su dueño, así que es quien edita. Sin proyecto, la tarea
        // es de quien la creó, o de quien creó su tarea principal.
        var ownerId = projectId is null ? (parent ?? task).UserId : userId;
        var assigneeIds = await ResolveAssigneesAsync(
            request.AssigneeIds,
            previousAssignees.Select(assignee => assignee.UserId).ToList(),
            teamId,
            ownerId,
            cancellationToken);

        task.UpdateDetails(
            title,
            description,
            request.Priority,
            request.DueDate
        );

        var previousStatusId = task.StatusId;
        var previousGroup = task.Status;

        var projectChanged = projectId != task.ProjectId;
        var teamChanged = teamId != task.Project?.TeamId;
        var newAssignees = new List<NewFollower>();

        task.AssignToProject(projectId, status);

        SetStatus(task, status, group);

        task.SetList(list);

        task.SetParent(parent);

        task.SetAssignees(assigneeIds);

        newAssignees.AddRange(GetNewAssignees(
            task,
            previousAssignees.Select(assignee => assignee.UserId).ToList()));

        foreach (var subtask in subtasks)
        {
            if (projectChanged)
            {
                var subtaskGroup = subtask.Status;
                var previousIds = subtask.Assignees
                    .Select(assignee => assignee.UserId)
                    .ToList();
                var subtaskStatus = FindEquivalentStatus(statuses, subtask);
                var subtaskAssigneeIds = await ResolveAssigneesAsync(
                    requestedIds: null,
                    previousIds,
                    teamId,
                    ownerId,
                    cancellationToken);

                subtask.AssignToProject(projectId, subtaskStatus);
                SetStatus(subtask, subtaskStatus, subtaskGroup);
                subtask.SetAssignees(subtaskAssigneeIds);
                newAssignees.AddRange(GetNewAssignees(subtask, previousIds));
            }

            subtask.SetList(list);
        }

        await taskRepository.UpdateAsync(task, cancellationToken);

        var statusChanged = task.StatusId != previousStatusId || task.Status != previousGroup;
        var dependencies = task.SpaceId != previousSpaceId
            ? await DetachAsync(userId, snapshots, cancellationToken)
            : DetachedRelations.None;
        var customFields = await SaveCustomFieldsAsync(
            new SaveCustomFields(
                task,
                teamId,
                ownerId,
                request.CustomFields,
                projectChanged,
                Subtasks: projectChanged ? subtasks : []),
            cancellationToken);

        await RecordHistoryAsync(
            userId,
            snapshots,
            dependencies.Changes,
            customFields,
            cancellationToken);

        // Las tareas relacionadas muestran el título y el estatus de esta.
        var relatedTasks = dependencies.RelatedTasks
            .Concat(statusChanged || task.Title.Value != previousTitle.Value
                ? await GetRelatedTasksAsync([task.Id], cancellationToken)
                : [])
            .ToList();

        if (teamChanged && followerService is not null)
        {
            await followerService.RemoveWithoutAccessAsync(
                [task.Id, .. subtasks.Select(subtask => subtask.Id)],
                teamId,
                ownerId,
                cancellationToken);
        }

        await AddFollowersAsync(teamId, newAssignees, cancellationToken);

        await NotifyAssignedAsync(
            userId,
            task,
            previousAssignees,
            teamId,
            cancellationToken);

        // AssignToProject solo cambia el identificador; el teamId ya se
        // resolvió a partir del proyecto destino.
        return new UpdatedTask(
            task,
            teamId,
            statusChanged,
            previousAssignees,
            previousLocation,
            relatedTasks);
    }

    private static IEnumerable<NewFollower> GetNewAssignees(
        TaskItem task,
        IReadOnlyCollection<Guid> previousIds)
    {
        return task.Assignees
            .Select(assignee => assignee.UserId)
            .Except(previousIds)
            .Select(userId => new NewFollower(task.Id, userId, FollowReasons.Assignee));
    }

    private Task AddFollowersAsync(
        Guid? teamId,
        IReadOnlyCollection<NewFollower> followers,
        CancellationToken cancellationToken)
    {
        return followerService?.AddAsync(teamId, followers, cancellationToken)
            ?? Task.CompletedTask;
    }

    /// <summary>Devuelve lo que cambió en cada tarea.</summary>
    private async Task<ILookup<Guid, TaskFieldChange>?> SaveCustomFieldsAsync(
        SaveCustomFields change,
        CancellationToken cancellationToken)
    {
        return customFieldService is null
            ? null
            : await customFieldService.SaveAsync(change, cancellationToken);
    }

    private Task NotifyAssignedAsync(
        Guid userId,
        TaskItem task,
        IReadOnlyCollection<TaskAssignee> previousAssignees,
        Guid? teamId,
        CancellationToken cancellationToken)
    {
        return notificationService?.NotifyAssignedAsync(
                userId,
                task,
                teamId,
                GetNewAssigneeIds(task, previousAssignees),
                cancellationToken)
            ?? Task.CompletedTask;
    }

    private static List<Guid> GetNewAssigneeIds(
        TaskItem task,
        IReadOnlyCollection<TaskAssignee> previousAssignees)
    {
        return task.Assignees
            .Select(assignee => assignee.UserId)
            .Except(previousAssignees.Select(assignee => assignee.UserId))
            .ToList();
    }

    private sealed record UpdatedTask(
        TaskItem Task,
        Guid? TeamId,
        bool StatusChanged,
        IReadOnlyCollection<TaskAssignee> PreviousAssignees,
        TaskLocation PreviousLocation,
        IReadOnlyList<RelatedTask> RelatedTasks);

    /// <summary>Una tarea con dependencias o vínculos con la que cambió.</summary>
    private sealed record RelatedTask(Guid Id, TaskLocation Location)
    {
        public static RelatedTask Of(TaskItem task)
        {
            return new RelatedTask(task.Id, GetLocation(task, task.Project?.TeamId));
        }
    }

    /// <summary>Relaciones que se quitaron, por tarea, y las tareas con las que se tenían.</summary>
    private sealed record DetachedRelations(
        ILookup<Guid, TaskFieldChange> Changes,
        IReadOnlyList<RelatedTask> RelatedTasks)
    {
        public static readonly DetachedRelations None = new(
            Array.Empty<Guid>().ToLookup(id => id, _ => (TaskFieldChange)null!),
            []);
    }

    /// <summary>Dónde se ve una tarea, y con eso a quién le interesan sus cambios.</summary>
    private sealed record TaskLocation(
        Guid? TeamId,
        Guid? ProjectId,
        Guid? ParentTaskId);

    private static TaskLocation GetLocation(TaskItem task, Guid? teamId)
    {
        return new TaskLocation(teamId, task.ProjectId, task.ParentTaskId);
    }

    private Task NotifyChangedAsync(Guid userId, Guid taskId, TaskLocation location)
    {
        return realtimeNotifier?.NotifyAsync(
                userId,
                location.TeamId,
                new RealtimeEvent(
                    RealtimeEventType.Task,
                    taskId,
                    location.ParentTaskId,
                    location.ProjectId))
            ?? Task.CompletedTask;
    }

    private async Task NotifyChangedAsync(
        Guid userId,
        IReadOnlyCollection<RelatedTask> relatedTasks)
    {
        foreach (var related in relatedTasks.Distinct())
        {
            await NotifyChangedAsync(userId, related.Id, related.Location);
        }
    }

    /// <summary>
    /// Tareas fuera de <paramref name="taskIds"/> que tienen dependencias o vínculos con ellas.
    /// </summary>
    private async Task<IReadOnlyList<RelatedTask>> GetRelatedTasksAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken)
    {
        var dependencies = dependencyRepository is null
            ? []
            : await dependencyRepository.GetByTaskIdsAsync(taskIds, cancellationToken);
        var links = linkRepository is null
            ? []
            : await linkRepository.GetByTaskIdsAsync(taskIds, cancellationToken);

        return dependencies
            .SelectMany(dependency => new[] { dependency.BlockingTask!, dependency.BlockedTask! })
            .Concat(links.SelectMany(link => new[] { link.Task!, link.OtherTask! }))
            .Where(task => !taskIds.Contains(task.Id))
            .Select(RelatedTask.Of)
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Quita las dependencias y los vínculos entre estas tareas y las demás, y lo guarda en el
    /// historial de las demás. Los que tienen entre ellas se conservan.
    /// </summary>
    private async Task<DetachedRelations> DetachAsync(
        Guid userId,
        IReadOnlyDictionary<TaskItem, TaskSnapshot> snapshots,
        CancellationToken cancellationToken)
    {
        var moved = snapshots.Values.ToDictionary(snapshot => snapshot.TaskId);
        bool IsSeparated(Guid first, Guid second) =>
            moved.ContainsKey(first) != moved.ContainsKey(second);

        // Cada relación, vista desde la tarea que se va y desde la que se queda.
        var relations =
            new List<(Guid MovedId, TaskField MovedField, TaskItem Other, TaskField OtherField)>();

        if (dependencyRepository is not null)
        {
            var dependencies = (await dependencyRepository.GetByTaskIdsAsync(
                    moved.Keys,
                    cancellationToken))
                .Where(item => IsSeparated(item.BlockingTaskId, item.BlockedTaskId))
                .ToList();

            relations.AddRange(dependencies.Select(item => moved.ContainsKey(item.BlockedTaskId)
                ? (item.BlockedTaskId, TaskField.WaitsFor, item.BlockingTask!, TaskField.Blocks)
                : (item.BlockingTaskId, TaskField.Blocks, item.BlockedTask!, TaskField.WaitsFor)));

            await dependencyRepository.RemoveAsync(dependencies, cancellationToken);
        }

        if (linkRepository is not null)
        {
            var links = (await linkRepository.GetByTaskIdsAsync(moved.Keys, cancellationToken))
                .Where(link => IsSeparated(link.TaskId, link.OtherTaskId))
                .ToList();

            relations.AddRange(links.Select(link =>
            {
                var movedId = moved.ContainsKey(link.TaskId) ? link.TaskId : link.OtherTaskId;
                var other = link.GetOther(movedId);

                return (movedId, link.GetField(movedId), other, link.GetField(other.Id));
            }));

            await linkRepository.RemoveAsync(links, cancellationToken);
        }

        if (historyRepository is not null)
        {
            var entries = relations
                .GroupBy(relation => relation.Other)
                .Select(group =>
                {
                    var teamId = group.Key.Project?.TeamId;

                    return TaskHistoryEntry.Create(
                        group.Key.Id,
                        userId,
                        teamId,
                        teamId,
                        RemoveLabels(group.Select(relation =>
                            (relation.OtherField, moved[relation.MovedId].Label))));
                })
                .ToList();

            await historyRepository.AddAsync(entries, cancellationToken);
        }

        return new DetachedRelations(
            relations
                .GroupBy(relation => relation.MovedId)
                .SelectMany(
                    group => RemoveLabels(group.Select(relation =>
                        (relation.MovedField, TaskSnapshot.GetLabel(relation.Other)))),
                    (group, change) => (TaskId: group.Key, Change: change))
                .ToLookup(item => item.TaskId, item => item.Change),
            relations.Select(relation => RelatedTask.Of(relation.Other)).ToList());
    }

    /// <summary>Un cambio por campo, con todas las tareas que se quitaron.</summary>
    private static List<TaskFieldChange> RemoveLabels(
        IEnumerable<(TaskField Field, string Label)> removed)
    {
        return removed
            .GroupBy(item => item.Field, item => item.Label)
            .Select(group => new TaskFieldChange(
                group.Key,
                string.Join(", ", group),
                newValue: null))
            .ToList();
    }

    /// <summary>Guarda lo que cambió desde que se tomaron los datos. Sin cambios, no guarda nada.</summary>
    private async Task RecordHistoryAsync(
        Guid userId,
        IReadOnlyDictionary<TaskItem, TaskSnapshot> snapshots,
        ILookup<Guid, TaskFieldChange> dependencies,
        ILookup<Guid, TaskFieldChange>? customFields,
        CancellationToken cancellationToken)
    {
        if (historyRepository is null)
        {
            return;
        }

        var entries = snapshots
            .Select(item => item.Value.CreateEntry(
                item.Key,
                userId,
                dependencies[item.Key.Id].Concat(customFields?[item.Key.Id] ?? [])))
            .OfType<TaskHistoryEntry>()
            .ToList();

        await historyRepository.AddAsync(entries, cancellationToken);
    }

    public async Task<TaskResponse> ChangeStatusAsync(
        Guid userId,
        Guid taskId,
        ChangeTaskStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateIdentifiers(userId, taskId);

        if (request.Status is null == request.StatusId is null)
        {
            throw new ValidationException(
                "Indica el estatus del proyecto o su grupo, pero no ambos.");
        }

        var (task, relatedTasks) = await taskRepository.RunExclusiveAsync(
            GetTaskIds(taskId),
            () => SaveStatusAsync(userId, taskId, request, cancellationToken),
            cancellationToken);

        var teamIdAfterStatusChange = task.Project?.TeamId;

        await NotifyChangedAsync(
            userId,
            task.Id,
            GetLocation(task, teamIdAfterStatusChange));
        await NotifyChangedAsync(userId, relatedTasks);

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

        return await MapToResponseAsync(task, cancellationToken);
    }

    private async Task<(TaskItem Task, IReadOnlyList<RelatedTask> RelatedTasks)> SaveStatusAsync(
        Guid userId,
        Guid taskId,
        ChangeTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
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

        var statuses = await GetStatusesAsync(
            task.ProjectId,
            cancellationToken);
        var group = request.Status ?? task.Status;
        var snapshots = new Dictionary<TaskItem, TaskSnapshot>
        {
            [task] = TaskSnapshot.Of(task)
        };

        SetStatus(
            task,
            ResolveStatus(statuses, request.StatusId, group, task.StatusId),
            group);

        await taskRepository.UpdateAsync(task, cancellationToken);
        await RecordHistoryAsync(
            userId,
            snapshots,
            DetachedRelations.None.Changes,
            customFields: null,
            cancellationToken);

        return (task, await GetRelatedTasksAsync([taskId], cancellationToken));
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, taskId);

        var (location, relatedTasks) = await taskRepository.RunExclusiveAsync(
            GetTaskIds(taskId),
            () => DeleteLockedAsync(userId, taskId, cancellationToken),
            cancellationToken);

        await NotifyChangedAsync(userId, taskId, location);
        await NotifyChangedAsync(userId, relatedTasks);
    }

    /// <summary>Devuelve dónde estaba la tarea y las que se relacionaban con ella.</summary>
    private async Task<(TaskLocation Location, IReadOnlyList<RelatedTask> RelatedTasks)> DeleteLockedAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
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
        var location = GetLocation(task, teamIdForDelete);
        var counts = await taskRepository.GetSubtaskCountsAsync(
            [taskId],
            cancellationToken);
        var subtaskCount = counts.GetValueOrDefault(taskId).Total;
        var message = subtaskCount switch
        {
            0 => $"Eliminó la tarea '{task.Title.Value}'.",
            1 => $"Eliminó la tarea '{task.Title.Value}' y su subtarea.",
            _ => $"Eliminó la tarea '{task.Title.Value}' y sus {subtaskCount} subtareas."
        };

        await RecordActivityAsync(
            userId,
            ActivityEventType.TaskDeleted,
            message,
            teamIdForDelete,
            task.ProjectId,
            task.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.TaskDeleted,
            "Task",
            message,
            task.Id,
            teamIdForDelete,
            cancellationToken);

        var subtasks = await taskRepository.GetSubtasksAsync(taskId, cancellationToken);
        var dependencies = await DetachAsync(
            userId,
            subtasks.Prepend(task).ToDictionary(item => item, TaskSnapshot.Of),
            cancellationToken);

        await taskRepository.DeleteAsync(task, cancellationToken);

        return (location, dependencies.RelatedTasks);
    }

    public async Task<PagedResponse<TaskResponse>> GetAllAsync(
        Guid userId,
        TaskQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        ValidateUserId(userId);

        var normalizedQuery = ValidateAndNormalizeQuery(query, userId);

        var (items, totalCount) = await taskRepository.GetPagedByUserIdAsync(
                userId,
                normalizedQuery,
                cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)query.PageSize
        );

        return new PagedResponse<TaskResponse>(
            Items: await MapToResponseAsync(items, cancellationToken),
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

        if (query.WithoutProject)
        {
            throw new ValidationException(
                "No se pueden pedir tareas sin proyecto dentro de un proyecto.");
        }

        var normalizedQuery = ValidateAndNormalizeQuery(query, userId);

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
            Items: await MapToResponseAsync(items, cancellationToken),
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

    private static List<Guid> GetTaskIds(params Guid?[] taskIds)
    {
        return taskIds.OfType<Guid>().Distinct().ToList();
    }

    private async Task<TaskItem?> ResolveParentAsync(
        Guid userId,
        Guid? parentTaskId,
        CancellationToken cancellationToken)
    {
        if (parentTaskId is null)
        {
            return null;
        }

        var parent = await taskRepository.GetByIdAsync(
                parentTaskId.Value,
                userId,
                cancellationToken)
            ?? throw new KeyNotFoundException("La tarea principal no existe.");

        return parent.ParentTaskId is null
            ? parent
            : throw new ValidationException(
                "Una subtarea no puede tener subtareas.");
    }

    /// <summary>Una subtarea siempre está en el proyecto y la lista de su tarea principal.</summary>
    private static (Guid? ProjectId, Guid? ListId) ResolveLocation(
        TaskItem? parent,
        Guid? projectId,
        Guid? listId)
    {
        if (parent is null)
        {
            return (projectId, listId);
        }

        if ((projectId is not null && projectId != parent.ProjectId)
            || (listId is not null && listId != parent.ListId))
        {
            throw new ValidationException(
                "La subtarea debe estar en el proyecto y la lista de su tarea principal.");
        }

        return (parent.ProjectId, parent.ListId);
    }

    private async Task EnsureHasRoomForSubtaskAsync(
        Guid parentTaskId,
        CancellationToken cancellationToken)
    {
        var counts = await taskRepository.GetSubtaskCountsAsync(
            [parentTaskId],
            cancellationToken);

        if (counts.GetValueOrDefault(parentTaskId).Total >= MaxSubtasksPerTask)
        {
            throw new ValidationException(
                $"Una tarea puede tener hasta {MaxSubtasksPerTask} subtareas.");
        }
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

        ProjectAccess.EnsureIsActive(await taskRepository.LockProjectStatusAsync(
            projectId.Value,
            cancellationToken));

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

    private async Task<ProjectList?> ResolveListAsync(
        Guid? projectId,
        Guid? listId,
        CancellationToken cancellationToken)
    {
        if (listId is null)
        {
            return null;
        }

        if (projectId is null)
        {
            throw new ValidationException(
                "Una tarea sin proyecto no puede tener lista.");
        }

        return await taskRepository.GetProjectListAsync(
                projectId.Value,
                listId.Value,
                cancellationToken)
            ?? throw new ValidationException(
                "La lista no pertenece al proyecto de la tarea.");
    }

    /// <summary>
    /// Una tarea personal siempre es de su dueño. En una de equipo se valida a las personas
    /// pedidas o, si no se indicaron, se conservan las que todavía se pueden asignar.
    /// </summary>
    private async Task<IReadOnlyList<Guid>> ResolveAssigneesAsync(
        IReadOnlyList<Guid>? requestedIds,
        IReadOnlyList<Guid> currentIds,
        Guid? teamId,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var requested = requestedIds?.Distinct().ToList();

        if (!teamId.HasValue)
        {
            if (requested is not null
                && (requested.Count != 1 || requested[0] != ownerId))
            {
                throw new ValidationException(
                    "Una tarea personal solo puede estar asignada a su dueño.");
            }

            return [ownerId];
        }

        var ids = requested ?? currentIds;

        if (ids.Count == 0 || teamRepository is null)
        {
            return ids;
        }

        var members = await teamRepository.GetMembersAsync(
            teamId.Value,
            cancellationToken);
        var assignable = members
            .Where(member => member.CanBeAssigned)
            .Select(member => member.UserId)
            .ToHashSet();

        if (requested is not null && !requested.All(assignable.Contains))
        {
            throw new ValidationException(
                "Solo se puede asignar la tarea a administradores o miembros del equipo.");
        }

        return ids.Where(assignable.Contains).ToList();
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

    internal static string GetStatusName(TaskItem task)
    {
        return task.ProjectStatus?.Name
            ?? ProjectStatus.DefaultName(task.Status);
    }

    internal static string GetStatusColor(TaskItem task)
    {
        return task.ProjectStatus?.Color
            ?? ProjectStatus.DefaultColor(task.Status);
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
        ProjectAccess.EnsureIsActive(task.Project?.Status);

        if (task.Project?.TeamId is not Guid teamId)
        {
            if (task.OwnerId != userId)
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
    TaskQueryRequest query,
    Guid userId)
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

        if (query.AssigneeId.HasValue && query.Unassigned)
        {
            throw new ValidationException(
                "Filtra por responsable o por tareas sin asignar, pero no por ambos.");
        }

        if (query.AssignedToMe && (query.AssigneeId.HasValue || query.Unassigned))
        {
            throw new ValidationException(
                "Pide tus tareas, las de otra persona o las que están sin asignar, pero no varias a la vez.");
        }

        if (query.ListId.HasValue && query.WithoutList)
        {
            throw new ValidationException(
                "Filtra por lista o por tareas sin lista, pero no por ambas.");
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
            AssigneeId = query.AssignedToMe ? userId : query.AssigneeId,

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

    /// <summary>En las tareas personales no se registra, porque la asignación es automática.</summary>
    private async Task RecordAssigneeChangesAsync(
        Guid userId,
        TaskItem task,
        IReadOnlyCollection<TaskAssignee> previous,
        Guid? teamId,
        CancellationToken cancellationToken)
    {
        if (!teamId.HasValue)
        {
            return;
        }

        var added = task.Assignees
            .ExceptBy(previous.Select(item => item.UserId), item => item.UserId)
            .ToList();
        var removed = previous
            .ExceptBy(task.Assignees.Select(item => item.UserId), item => item.UserId)
            .ToList();

        var messages = new List<string>();

        if (added.Count > 0)
        {
            messages.Add($"Asignó a {JoinNames(added)} a la tarea '{task.Title.Value}'.");
        }

        if (removed.Count > 0)
        {
            messages.Add($"Quitó a {JoinNames(removed)} de la tarea '{task.Title.Value}'.");
        }

        foreach (var message in messages)
        {
            await RecordActivityAsync(
                userId,
                ActivityEventType.TaskAssigneesChanged,
                message,
                teamId,
                task.ProjectId,
                task.Id,
                cancellationToken);

            await RecordAuditAsync(
                userId,
                AuditAction.TaskUpdated,
                "Task",
                message,
                task.Id,
                teamId,
                cancellationToken);
        }
    }

    /// <summary>
    /// "Ana, Luis y Eva". Los nombres que no caben en el límite de los registros solo se cuentan.
    /// </summary>
    private static string JoinNames(IReadOnlyCollection<TaskAssignee> assignees)
    {
        const int maxLength = 200;

        var names = assignees
            .Select(GetAssigneeName)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var shown = new List<string>();

        foreach (var name in names)
        {
            if (shown.Sum(item => item.Length + 2) + name.Length > maxLength)
            {
                break;
            }

            shown.Add(name);
        }

        if (shown.Count == 0)
        {
            return names.Count == 1 ? "una persona" : $"{names.Count} personas";
        }

        if (shown.Count < names.Count)
        {
            shown.Add($"{names.Count - shown.Count} más");
        }

        return shown.Count == 1
            ? shown[0]
            : $"{string.Join(", ", shown.SkipLast(1))} y {shown[^1]}";
    }

    internal static string GetAssigneeName(TaskAssignee assignee)
    {
        return assignee.User?.FullName?.FullName
            ?? assignee.User?.Email.Value
            ?? "Usuario";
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

    /// <summary>Los responsables nuevos ya recibieron el aviso de la asignación.</summary>
    private async Task ProcessMentionsAsync(
        Guid userId,
        TaskItem task,
        IReadOnlyCollection<TaskAssignee> previousAssignees,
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
            GetNewAssigneeIds(task, previousAssignees),
            cancellationToken);
    }

    private async Task<TaskResponse> MapToResponseAsync(
        TaskItem task,
        CancellationToken cancellationToken)
    {
        return (await MapToResponseAsync([task], cancellationToken))[0];
    }

    private async Task<IReadOnlyList<TaskResponse>> MapToResponseAsync(
        IReadOnlyList<TaskItem> tasks,
        CancellationToken cancellationToken)
    {
        var parentIds = tasks
            .Where(task => task.ParentTaskId is null)
            .Select(task => task.Id)
            .ToList();
        IReadOnlyDictionary<Guid, SubtaskCounts> counts = parentIds.Count > 0
            ? await taskRepository.GetSubtaskCountsAsync(parentIds, cancellationToken)
            : new Dictionary<Guid, SubtaskCounts>();

        IReadOnlyDictionary<Guid, int> openBlockers =
            tasks.Count > 0 && dependencyRepository is not null
                ? await dependencyRepository.GetOpenBlockerCountsAsync(
                    tasks.Select(task => task.Id).ToList(),
                    cancellationToken)
                : new Dictionary<Guid, int>();

        IReadOnlyDictionary<Guid, ChecklistCounts> checklistItems =
            tasks.Count > 0 && checklistRepository is not null
                ? await checklistRepository.GetCountsAsync(
                    tasks.Select(task => task.Id).ToList(),
                    cancellationToken)
                : new Dictionary<Guid, ChecklistCounts>();

        var customFields = tasks.Count > 0 && customFieldService is not null
            ? await customFieldService.GetAsync(
                tasks.Select(task => task.Id).ToList(),
                cancellationToken)
            : new Dictionary<Guid, IReadOnlyList<CustomFieldValueResponse>>();

        return tasks
            .Select(task => MapToResponse(
                task,
                counts.GetValueOrDefault(task.Id),
                openBlockers.GetValueOrDefault(task.Id),
                checklistItems.GetValueOrDefault(task.Id),
                customFields.GetValueOrDefault(task.Id) ?? []))
            .ToList();
    }

    private static TaskResponse MapToResponse(
        TaskItem task,
        SubtaskCounts subtasks,
        int openBlockers,
        ChecklistCounts checklistItems,
        IReadOnlyList<CustomFieldValueResponse> customFields)
    {
        return new TaskResponse(
            Id: task.Id,
            Identifier: task.Identifier?.ToString(),
            Title: task.Title.Value,
            Description: task.Description?.Value,
            Status: task.Status,
            StatusId: task.StatusId,
            StatusName: GetStatusName(task),
            StatusColor: GetStatusColor(task),
            Priority: task.Priority,
            DueDate: task.DueDate,
            StartedAt: task.StartedAt,
            CompletedAt: task.CompletedAt,
            ProjectId: task.ProjectId,
            ProjectName: task.Project?.Name.Value,
            ProjectColor: task.Project?.Color,
            ProjectStatus: task.Project?.Status,
            ListId: task.ListId,
            ListName: task.List?.Name,
            ParentTaskId: task.ParentTaskId,
            ParentTaskTitle: task.ParentTask?.Title.Value,
            SubtaskCount: subtasks.Total,
            CompletedSubtaskCount: subtasks.Completed,
            OpenBlockerCount: openBlockers,
            ChecklistItemCount: checklistItems.Total,
            CompletedChecklistItemCount: checklistItems.Completed,
            CreatedById: task.UserId,
            CreatedByName: task.Creator?.FullName?.FullName
                ?? task.Creator?.Email.Value,
            Assignees: task.Assignees
                .Select(assignee => new TaskAssigneeResponse(
                    UserId: assignee.UserId,
                    Name: GetAssigneeName(assignee),
                    ProfilePhotoUrl: assignee.User?.ProfilePhotoUrl?.Value))
                .OrderBy(assignee => assignee.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList(),
            CustomFields: customFields,
            CreatedAt: task.CreatedAt,
            UpdatedAt: task.UpdatedAt
        );
    }
}
