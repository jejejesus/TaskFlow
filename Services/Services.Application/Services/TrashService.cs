using Services.Application.DTOs;
using Services.Application.DTOs.Activity;
using Services.Application.DTOs.Realtime;
using Services.Application.DTOs.Trash;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

/// <summary>Tareas eliminadas. <see cref="TaskService"/> es quien las mueve a la papelera.</summary>
public sealed class TrashService(
    ITrashRepository trashRepository,
    ITaskRepository taskRepository,
    ITeamRepository teamRepository,
    ITaskDependencyRepository dependencyRepository,
    ITaskLinkRepository linkRepository,
    ITaskHistoryRepository historyRepository,
    IActivityService activityService,
    IAuditLogService auditLogService,
    IRealtimeNotifier realtimeNotifier,
    TimeProvider timeProvider
) : ITrashService
{
    public async Task<PagedResponse<TrashedTaskResponse>> GetAsync(
        Guid userId,
        TrashQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            throw new ValidationException("La página debe ser mayor o igual a 1.");
        }

        if (query.PageSize is < 1 or > 100)
        {
            throw new ValidationException("El tamaño de página debe estar entre 1 y 100.");
        }

        var (items, totalCount) = await trashRepository.GetPagedAsync(
            userId,
            query with { Search = RelatedTasks.NormalizeSearch(query.Search) },
            cancellationToken);

        return new PagedResponse<TrashedTaskResponse>(
            Items: await MapToResponseAsync(items, cancellationToken),
            Page: query.Page,
            PageSize: query.PageSize,
            TotalCount: totalCount,
            TotalPages: (int)Math.Ceiling(totalCount / (double)query.PageSize));
    }

    public async Task<TrashedTaskResponse> GetByIdAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var task = await GetTaskAsync(userId, taskId, cancellationToken);

        return (await MapToResponseAsync([task], cancellationToken))[0];
    }

    public async Task RestoreAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        // La tarea principal no cambia mientras la subtarea está en la papelera.
        var parentId = (await GetTaskAsync(userId, taskId, cancellationToken)).ParentTaskId;

        var (task, relations) = await taskRepository.RunExclusiveAsync(
            parentId is Guid id ? [taskId, id] : [taskId],
            () => RestoreLockedAsync(userId, taskId, cancellationToken),
            cancellationToken);

        await NotifyChangedAsync(userId, task);

        foreach (var other in relations.Select(relation => relation.Other).Distinct())
        {
            await NotifyChangedAsync(userId, other);
        }
    }

    private async Task<(TaskItem Task, IReadOnlyList<TaskRelation> Relations)> RestoreLockedAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var task = await GetEditableTaskAsync(userId, taskId, cancellationToken);

        if (task.ParentTask is TaskItem parent)
        {
            if (parent.IsInTrash)
            {
                throw new ValidationException(
                    $"Su tarea principal, '{parent.Title.Value}', también está en la papelera. Restáurala primero.");
            }

            var counts = await taskRepository.GetSubtaskCountsAsync(
                [parent.Id],
                cancellationToken);

            if (counts.GetValueOrDefault(parent.Id).Total >= TaskService.MaxSubtasksPerTask)
            {
                throw new ValidationException(
                    $"'{parent.Title.Value}' ya tiene {TaskService.MaxSubtasksPerTask} subtareas, que es el máximo.");
            }
        }

        var restored = task.Restore(await taskRepository.GetSubtasksAsync(
            taskId,
            includeTrash: true,
            cancellationToken));

        await taskRepository.UpdateAsync(task, cancellationToken);

        // Sus dependencias y vínculos se vuelven a ver en las otras tareas.
        var labels = restored.Prepend(task).ToDictionary(item => item.Id, TaskSnapshot.GetLabel);
        var relations = await RelatedTasks.GetRelationsAsync(
            dependencyRepository,
            linkRepository,
            labels.Keys,
            cancellationToken);

        await historyRepository.AddAsync(
            RelatedTasks.CreateHistoryEntries(userId, relations, labels, added: true),
            cancellationToken);
        await RecordAsync(
            userId,
            task,
            ActivityEventType.TaskRestored,
            AuditAction.TaskRestored,
            $"Restauró la tarea '{task.Title.Value}'{DescribeSubtasks(restored.Count)}.",
            cancellationToken);

        return (task, relations);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var task = await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                var task = await GetEditableTaskAsync(userId, taskId, cancellationToken);
                var counts = await trashRepository.GetSubtaskCountsAsync(
                    [taskId],
                    cancellationToken);

                await RecordAsync(
                    userId,
                    task,
                    ActivityEventType.TaskPermanentlyDeleted,
                    AuditAction.TaskPermanentlyDeleted,
                    $"Eliminó definitivamente la tarea '{task.Title.Value}'{DescribeSubtasks(counts.GetValueOrDefault(taskId))}.",
                    cancellationToken);
                await taskRepository.DeleteAsync(task, cancellationToken);

                return task;
            },
            cancellationToken);

        await NotifyChangedAsync(userId, task);
    }

    public Task<int> DeleteExpiredAsync(CancellationToken cancellationToken = default)
    {
        return trashRepository.DeleteOlderThanAsync(
            timeProvider.GetUtcNow() - TaskItem.TrashRetention,
            cancellationToken);
    }

    private async Task<TaskItem> GetTaskAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return await trashRepository.GetByIdAsync(taskId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("La tarea no está en la papelera.");
    }

    /// <summary>Quien puede ver una tarea personal es su dueño.</summary>
    private async Task<TaskItem> GetEditableTaskAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var task = await GetTaskAsync(userId, taskId, cancellationToken);

        ProjectAccess.EnsureIsActive(task.Project?.Status);

        if (task.Project?.TeamId is Guid teamId)
        {
            var membership = await teamRepository.GetMembershipAsync(
                teamId,
                userId,
                cancellationToken);

            // El rol pudo cambiar desde que se consultó la tarea.
            if (membership is null or { Role: TeamRole.Viewer })
            {
                throw new ForbiddenException(
                    "Los usuarios con rol de solo lectura no pueden restaurar ni eliminar tareas.");
            }
        }

        return task;
    }

    private static string DescribeSubtasks(int count)
    {
        return count switch
        {
            0 => string.Empty,
            1 => " y su subtarea",
            _ => $" y sus {count} subtareas"
        };
    }

    private Task NotifyChangedAsync(Guid userId, TaskItem task)
    {
        return realtimeNotifier.NotifyAsync(
            userId,
            task.Project?.TeamId,
            new RealtimeEvent(
                RealtimeEventType.Task,
                task.Id,
                task.ParentTaskId,
                task.ProjectId));
    }

    private async Task RecordAsync(
        Guid userId,
        TaskItem task,
        ActivityEventType type,
        AuditAction action,
        string message,
        CancellationToken cancellationToken)
    {
        await activityService.RecordAsync(
            new ActivityEventRequest(
                ActorUserId: userId,
                Type: type,
                Message: message,
                TeamId: task.Project?.TeamId,
                ProjectId: task.ProjectId,
                TaskId: task.Id),
            cancellationToken);

        await auditLogService.RecordAsync(
            userId,
            action,
            "Task",
            message,
            task.Id,
            task.Project?.TeamId,
            cancellationToken: cancellationToken);
    }

    private async Task<IReadOnlyList<TrashedTaskResponse>> MapToResponseAsync(
        IReadOnlyList<TaskItem> tasks,
        CancellationToken cancellationToken)
    {
        var subtaskCounts = await trashRepository.GetSubtaskCountsAsync(
            tasks.Select(task => task.Id).ToList(),
            cancellationToken);

        return tasks
            .Select(task => new TrashedTaskResponse(
                Id: task.Id,
                Identifier: task.Identifier?.ToString(),
                Title: task.Title.Value,
                StatusName: TaskService.GetStatusName(task),
                StatusColor: TaskService.GetStatusColor(task),
                ProjectId: task.ProjectId,
                ProjectName: task.Project?.Name.Value,
                ProjectColor: task.Project?.Color,
                ProjectStatus: task.Project?.Status,
                ParentTaskId: task.ParentTaskId,
                ParentTaskTitle: task.ParentTask?.Title.Value,
                ParentIsInTrash: task.ParentTask?.IsInTrash ?? false,
                SubtaskCount: subtaskCounts.GetValueOrDefault(task.Id),
                DeletedAt: task.DeletedAt!.Value,
                DeletedById: task.DeletedById!.Value,
                DeletedByName: task.DeletedBy?.FullName?.FullName
                    ?? task.DeletedBy?.Email.Value
                    ?? "Usuario",
                DeletedByPhotoUrl: task.DeletedBy?.ProfilePhotoUrl?.Value,
                ExpiresAt: task.DeletedAt.Value + TaskItem.TrashRetention))
            .ToList();
    }
}
