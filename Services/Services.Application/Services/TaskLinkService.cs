using Services.Application.DTOs.Dependencies;
using Services.Application.DTOs.Links;
using Services.Application.DTOs.Realtime;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class TaskLinkService(
    ITaskLinkRepository linkRepository,
    ITaskRepository taskRepository,
    ITaskHistoryRepository historyRepository,
    IRealtimeNotifier realtimeNotifier
) : ITaskLinkService
{
    public const int MaxLinksPerTask = 50;

    public async Task<IReadOnlyList<TaskLinkResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        await GetTaskAsync(userId, taskId, cancellationToken);

        var links = await linkRepository.GetByTaskIdsAsync([taskId], cancellationToken: cancellationToken);

        return links
            .Select(link => MapToResponse(link, taskId))
            .OrderBy(link => link.Type)
            .ToList();
    }

    public async Task<IReadOnlyList<RelatedTaskResponse>> SearchCandidatesAsync(
        Guid userId,
        Guid taskId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var text = RelatedTasks.NormalizeSearch(search);
        var task = await GetTaskAsync(userId, taskId, cancellationToken);
        var candidates = await linkRepository.SearchCandidatesAsync(
            task,
            text,
            RelatedTasks.MaxCandidates,
            cancellationToken);

        return candidates.Select(RelatedTasks.MapToResponse).ToList();
    }

    public async Task<TaskLinkResponse> AddAsync(
        Guid userId,
        Guid taskId,
        AddTaskLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.IsDefined(request.Type))
        {
            throw new ValidationException("El tipo de vínculo no es válido.");
        }

        if (request.TaskId == taskId)
        {
            throw new ValidationException("Una tarea no se puede vincular consigo misma.");
        }

        // Con ambas tareas bloqueadas, nadie más las vincula, las cambia de equipo ni las elimina.
        var link = await taskRepository.RunExclusiveAsync(
            [taskId, request.TaskId],
            () => SaveNewAsync(userId, taskId, request, cancellationToken),
            cancellationToken);

        await NotifyChangedAsync(userId, link);

        return MapToResponse(link, taskId);
    }

    private async Task<TaskLink> SaveNewAsync(
        Guid userId,
        Guid taskId,
        AddTaskLinkRequest request,
        CancellationToken cancellationToken)
    {
        var task = await GetEditableTaskAsync(userId, taskId, cancellationToken);
        var other = await taskRepository.GetByIdAsync(request.TaskId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("La tarea elegida no existe.");

        ProjectAccess.EnsureIsActive(other.Project?.Status);

        if (task.SpaceId != other.SpaceId)
        {
            throw new ValidationException(
                "Solo se pueden vincular tareas del mismo equipo, o tareas personales entre sí.");
        }

        var current = await linkRepository.GetByTaskIdsAsync(
            [task.Id, other.Id],
            cancellationToken: cancellationToken);

        if (current.Any(link => link.TaskId == task.Id && link.OtherTaskId == other.Id
            || link.TaskId == other.Id && link.OtherTaskId == task.Id))
        {
            throw new ValidationException("Esas tareas ya están vinculadas.");
        }

        foreach (var item in new[] { task, other })
        {
            var count = current.Count(link => link.TaskId == item.Id
                || link.OtherTaskId == item.Id);

            if (count >= MaxLinksPerTask)
            {
                throw new ValidationException(
                    $"'{item.Title.Value}' ya tiene {MaxLinksPerTask} vínculos, que es el máximo.");
            }
        }

        var (kind, first, second) = request.Type switch
        {
            TaskLinkType.DuplicateOf => (TaskLinkKind.Duplicate, task, other),
            TaskLinkType.DuplicatedBy => (TaskLinkKind.Duplicate, other, task),
            _ => (TaskLinkKind.Related, task, other)
        };

        if (kind == TaskLinkKind.Duplicate)
        {
            EnsureCanBeDuplicate(current, duplicate: first, original: second);
            await RemoveFromTrashAsync(userId, first, second, cancellationToken);
        }

        var newLink = TaskLink.Create(kind, first, second);

        await linkRepository.AddAsync(newLink, cancellationToken);
        await RecordAsync(userId, newLink, added: true, cancellationToken);

        return newLink;
    }

    /// <summary>
    /// Cada duplicada tiene una sola original, que no es a su vez una duplicada. Así no se forman
    /// cadenas ni ciclos.
    /// </summary>
    private static void EnsureCanBeDuplicate(
        IReadOnlyList<TaskLink> links,
        TaskItem duplicate,
        TaskItem original)
    {
        foreach (var (task, advice) in new[]
        {
            (duplicate, "Quita antes ese vínculo."),
            (original, "Elige esa como original.")
        })
        {
            var link = links.FirstOrDefault(item => item.Kind == TaskLinkKind.Duplicate
                && item.TaskId == task.Id);

            if (link is not null)
            {
                throw new ValidationException(
                    $"'{task.Title.Value}' ya es una duplicada de '{link.OtherTask!.Title.Value}'. {advice}");
            }
        }

        var copy = links.FirstOrDefault(item => item.Kind == TaskLinkKind.Duplicate
            && item.OtherTaskId == duplicate.Id);

        if (copy is not null)
        {
            throw new ValidationException(
                $"'{duplicate.Title.Value}' ya es la original de '{copy.Task!.Title.Value}'. Quita antes ese vínculo.");
        }
    }

    /// <summary>
    /// Quita los vínculos con tareas de la papelera que ya no serían válidos: nadie los ve ni los
    /// puede quitar, y volverían al restaurarlas.
    /// </summary>
    private async Task RemoveFromTrashAsync(
        Guid userId,
        TaskItem duplicate,
        TaskItem original,
        CancellationToken cancellationToken)
    {
        var hidden = (await linkRepository.GetByTaskIdsAsync(
                [duplicate.Id, original.Id],
                includeTrash: true,
                cancellationToken))
            .Where(link => link.Kind == TaskLinkKind.Duplicate
                && (link.Task!.IsInTrash || link.OtherTask!.IsInTrash)
                && (link.TaskId == duplicate.Id
                    || link.TaskId == original.Id
                    || link.OtherTaskId == duplicate.Id))
            .ToList();

        foreach (var link in hidden)
        {
            await RecordAsync(userId, link, added: false, cancellationToken);
        }

        await linkRepository.RemoveAsync(hidden, cancellationToken);
    }

    public async Task RemoveAsync(
        Guid userId,
        Guid taskId,
        Guid linkId,
        CancellationToken cancellationToken = default)
    {
        var link = await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                await GetEditableTaskAsync(userId, taskId, cancellationToken);

                var links = await linkRepository.GetByTaskIdsAsync([taskId], cancellationToken: cancellationToken);
                var link = links.FirstOrDefault(item => item.Id == linkId)
                    ?? throw new KeyNotFoundException("El vínculo no existe.");

                await RecordAsync(userId, link, added: false, cancellationToken);
                await linkRepository.RemoveAsync([link], cancellationToken);

                return link;
            },
            cancellationToken);

        await NotifyChangedAsync(userId, link);
    }

    private async Task<TaskItem> GetTaskAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return await taskRepository.GetByIdAsync(taskId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("La tarea no existe.");
    }

    /// <summary>
    /// Las dos tareas son del mismo espacio, así que el permiso en una también sirve en la otra.
    /// </summary>
    private async Task<TaskItem> GetEditableTaskAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var access = await taskRepository.GetAccessAsync(taskId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("La tarea no existe.");

        ProjectAccess.EnsureIsActive(access.ProjectStatus);

        if (!access.CanContribute)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden modificar tareas.");
        }

        return await GetTaskAsync(userId, taskId, cancellationToken);
    }

    /// <summary>
    /// El vínculo queda en el historial de las dos tareas, salvo en el de la que ya no lo veía
    /// porque la otra está en la papelera.
    /// </summary>
    private Task RecordAsync(
        Guid userId,
        TaskLink link,
        bool added,
        CancellationToken cancellationToken)
    {
        return historyRepository.AddAsync(
            new[] { link.Task!, link.OtherTask! }
                .Where(task => !link.GetOther(task.Id).IsInTrash)
                .Select(task => RelatedTasks.CreateHistoryEntry(
                    userId,
                    task,
                    link.GetField(task.Id),
                    link.GetOther(task.Id),
                    added))
                .ToList(),
            cancellationToken);
    }

    private async Task NotifyChangedAsync(Guid userId, TaskLink link)
    {
        foreach (var task in new[] { link.Task!, link.OtherTask! })
        {
            await realtimeNotifier.NotifyAsync(
                userId,
                task.Project?.TeamId,
                new RealtimeEvent(
                    RealtimeEventType.Task,
                    task.Id,
                    task.ParentTaskId,
                    task.ProjectId));
        }
    }

    private static TaskLinkResponse MapToResponse(TaskLink link, Guid taskId)
    {
        return new TaskLinkResponse(
            link.Id,
            link.GetField(taskId) switch
            {
                TaskField.DuplicateOf => TaskLinkType.DuplicateOf,
                TaskField.DuplicatedBy => TaskLinkType.DuplicatedBy,
                _ => TaskLinkType.RelatedTo
            },
            RelatedTasks.MapToResponse(link.GetOther(taskId)));
    }
}
