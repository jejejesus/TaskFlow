using Services.Application.DTOs.Checklists;
using Services.Application.DTOs.Realtime;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class TaskChecklistService(
    ITaskChecklistRepository checklistRepository,
    ITaskRepository taskRepository,
    IRealtimeNotifier realtimeNotifier
) : ITaskChecklistService
{
    public async Task<IReadOnlyList<ChecklistResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        if (await taskRepository.GetAccessAsync(taskId, userId, cancellationToken) is null)
        {
            throw TaskNotFound();
        }

        var checklists = await checklistRepository.GetByTaskIdAsync(taskId, cancellationToken);

        return checklists.Select(MapToResponse).ToList();
    }

    public Task<ChecklistResponse> CreateAsync(
        Guid userId,
        Guid taskId,
        CreateChecklistRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ChangeAsync(
            userId,
            taskId,
            async checklists =>
            {
                if (checklists.Count >= TaskChecklist.MaxPerTask)
                {
                    throw new ValidationException(
                        $"Una tarea puede tener hasta {TaskChecklist.MaxPerTask} listas de verificación.");
                }

                var checklist = TaskChecklist.Create(taskId, request.Name, checklists.Count);

                await checklistRepository.AddAsync(checklist, cancellationToken);

                return MapToResponse(checklist);
            },
            cancellationToken);
    }

    public Task<ChecklistResponse> UpdateAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        UpdateChecklistRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ChangeAsync(
            userId,
            taskId,
            async checklists =>
            {
                var checklist = FindChecklist(checklists, checklistId);

                checklist.Rename(request.Name);

                if (request.Position is int position)
                {
                    if (position < 0 || position >= checklists.Count)
                    {
                        throw new ValidationException("La posición de la lista no es válida.");
                    }

                    checklists.Remove(checklist);
                    checklists.Insert(position, checklist);
                    Renumber(checklists);
                }

                await checklistRepository.SaveChangesAsync(cancellationToken);

                return MapToResponse(checklist);
            },
            cancellationToken);
    }

    public Task DeleteAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            userId,
            taskId,
            async checklists =>
            {
                var checklist = FindChecklist(checklists, checklistId);

                checklists.Remove(checklist);
                Renumber(checklists);
                await checklistRepository.RemoveAsync(checklist, cancellationToken);

                return true;
            },
            cancellationToken);
    }

    public Task<ChecklistItemResponse> AddItemAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        AddChecklistItemRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ChangeAsync(
            userId,
            taskId,
            async checklists =>
            {
                var item = FindChecklist(checklists, checklistId).AddItem(request.Text);

                await checklistRepository.SaveChangesAsync(cancellationToken);

                return MapToResponse(item);
            },
            cancellationToken);
    }

    public Task<ChecklistItemResponse> UpdateItemAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        Guid itemId,
        UpdateChecklistItemRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ChangeAsync(
            userId,
            taskId,
            async checklists =>
            {
                var checklist = FindChecklist(checklists, checklistId);
                var item = FindItem(checklist, itemId);

                if (request.Text is not null)
                {
                    item.Edit(request.Text);
                }

                if (request.IsCompleted is bool isCompleted)
                {
                    item.SetCompleted(isCompleted);
                }

                if (request.Position is int position)
                {
                    checklist.MoveItem(item, position);
                }

                await checklistRepository.SaveChangesAsync(cancellationToken);

                return MapToResponse(item);
            },
            cancellationToken);
    }

    public Task DeleteItemAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        Guid itemId,
        CancellationToken cancellationToken = default)
    {
        return ChangeAsync(
            userId,
            taskId,
            async checklists =>
            {
                var checklist = FindChecklist(checklists, checklistId);

                checklist.RemoveItem(FindItem(checklist, itemId));
                await checklistRepository.SaveChangesAsync(cancellationToken);

                return true;
            },
            cancellationToken);
    }

    /// <summary>
    /// Ejecuta el cambio si la persona puede modificar la tarea. Con la tarea bloqueada, dos
    /// personas no pueden dejar repetidas las posiciones.
    /// </summary>
    private async Task<T> ChangeAsync<T>(
        Guid userId,
        Guid taskId,
        Func<List<TaskChecklist>, Task<T>> change,
        CancellationToken cancellationToken)
    {
        var (result, access) = await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                var access = await taskRepository.GetAccessAsync(taskId, userId, cancellationToken)
                    ?? throw TaskNotFound();

                ProjectAccess.EnsureIsActive(access.ProjectStatus);

                if (!access.CanContribute)
                {
                    throw new ForbiddenException(
                        "Los usuarios con rol de solo lectura no pueden modificar tareas.");
                }

                var checklists = await checklistRepository.GetByTaskIdAsync(
                    taskId,
                    cancellationToken);

                return (await change(checklists.ToList()), access);
            },
            cancellationToken);

        // El avance también se ve en la lista y en el kanban.
        await realtimeNotifier.NotifyAsync(
            userId,
            access.TeamId,
            new RealtimeEvent(RealtimeEventType.Task, taskId, ProjectId: access.ProjectId));

        return result;
    }

    private static KeyNotFoundException TaskNotFound()
    {
        return new KeyNotFoundException("La tarea no existe.");
    }

    private static TaskChecklist FindChecklist(
        IEnumerable<TaskChecklist> checklists,
        Guid checklistId)
    {
        return checklists.FirstOrDefault(checklist => checklist.Id == checklistId)
            ?? throw new KeyNotFoundException("La lista de verificación ya no existe.");
    }

    private static ChecklistItem FindItem(TaskChecklist checklist, Guid itemId)
    {
        return checklist.Items.FirstOrDefault(item => item.Id == itemId)
            ?? throw new KeyNotFoundException("El elemento ya no existe.");
    }

    private static void Renumber(IReadOnlyList<TaskChecklist> checklists)
    {
        for (var index = 0; index < checklists.Count; index++)
        {
            checklists[index].MoveTo(index);
        }
    }

    private static ChecklistResponse MapToResponse(TaskChecklist checklist)
    {
        return new ChecklistResponse(
            Id: checklist.Id,
            Name: checklist.Name,
            Position: checklist.Position,
            Items: checklist.GetOrderedItems().Select(MapToResponse).ToList());
    }

    private static ChecklistItemResponse MapToResponse(ChecklistItem item)
    {
        return new ChecklistItemResponse(
            Id: item.Id,
            Text: item.Text,
            IsCompleted: item.IsCompleted,
            Position: item.Position);
    }
}
