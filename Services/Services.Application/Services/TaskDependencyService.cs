using Services.Application.DTOs.Dependencies;
using Services.Application.DTOs.Realtime;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class TaskDependencyService(
    ITaskDependencyRepository dependencyRepository,
    ITaskRepository taskRepository,
    ITaskHistoryRepository historyRepository,
    IRealtimeNotifier realtimeNotifier
) : ITaskDependencyService
{
    public const int MaxDependenciesPerTask = 50;

    private const int MaxCandidates = 20;
    private const int MaxSearchLength = 200;

    public async Task<IReadOnlyList<TaskDependencyResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        await GetTaskAsync(userId, taskId, cancellationToken);

        var dependencies = await dependencyRepository.GetByTaskIdsAsync(
            [taskId],
            cancellationToken);

        return dependencies
            .Select(dependency => MapToResponse(dependency, taskId))
            .OrderBy(dependency => dependency.Type)
            .ToList();
    }

    public async Task<IReadOnlyList<RelatedTaskResponse>> SearchCandidatesAsync(
        Guid userId,
        Guid taskId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var text = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        if (text?.Length > MaxSearchLength)
        {
            throw new ValidationException(
                $"La búsqueda no puede superar los {MaxSearchLength} caracteres.");
        }

        var task = await GetTaskAsync(userId, taskId, cancellationToken);
        var candidates = await dependencyRepository.SearchCandidatesAsync(
            task,
            text,
            MaxCandidates,
            cancellationToken);

        return candidates.Select(MapToResponse).ToList();
    }

    public async Task<TaskDependencyResponse> AddAsync(
        Guid userId,
        Guid taskId,
        AddTaskDependencyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!Enum.IsDefined(request.Type))
        {
            throw new ValidationException("El tipo de dependencia no es válido.");
        }

        if (request.TaskId == taskId)
        {
            throw new ValidationException("Una tarea no puede depender de sí misma.");
        }

        // Con ambas tareas bloqueadas, ninguna cambia de equipo ni se elimina mientras tanto.
        var dependency = await taskRepository.RunExclusiveAsync(
            [taskId, request.TaskId],
            () => SaveNewAsync(userId, taskId, request, cancellationToken),
            cancellationToken);

        await NotifyChangedAsync(userId, dependency);

        return MapToResponse(dependency, taskId);
    }

    private async Task<TaskDependency> SaveNewAsync(
        Guid userId,
        Guid taskId,
        AddTaskDependencyRequest request,
        CancellationToken cancellationToken)
    {
        var task = await GetEditableTaskAsync(userId, taskId, cancellationToken);
        var other = await taskRepository.GetByIdAsync(request.TaskId, userId, cancellationToken)
            ?? throw new KeyNotFoundException("La tarea elegida no existe.");

        if (task.SpaceId != other.SpaceId)
        {
            throw new ValidationException(
                "Solo se pueden relacionar tareas del mismo equipo, o tareas personales entre sí.");
        }

        var (blocking, blocked) = request.Type == TaskDependencyType.WaitsFor
            ? (other, task)
            : (task, other);

        // Desde aquí nadie más agrega dependencias en el espacio, así que el ciclo que se busca
        // tampoco puede aparecer después.
        await dependencyRepository.LockSpaceAsync(task.SpaceId, cancellationToken);

        var current = await dependencyRepository.GetByTaskIdsAsync(
            [task.Id, other.Id],
            cancellationToken);

        if (current.Any(item => item.BlockingTaskId == blocking.Id
            && item.BlockedTaskId == blocked.Id))
        {
            throw new ValidationException("Esa dependencia ya existe.");
        }

        foreach (var item in new[] { task, other })
        {
            var count = current.Count(dependency => dependency.BlockingTaskId == item.Id
                || dependency.BlockedTaskId == item.Id);

            if (count >= MaxDependenciesPerTask)
            {
                throw new ValidationException(
                    $"'{item.Title.Value}' ya tiene {MaxDependenciesPerTask} dependencias, que es el máximo.");
            }
        }

        var path = await dependencyRepository.FindPathAsync(
            blocked.Id,
            blocking.Id,
            cancellationToken);

        if (path.Count > 0)
        {
            throw new ValidationException(DescribeCycle(path));
        }

        var dependency = TaskDependency.Create(blocking, blocked);

        await dependencyRepository.AddAsync(dependency, cancellationToken);
        await RecordAsync(userId, dependency, added: true, cancellationToken);

        return dependency;
    }

    public async Task RemoveAsync(
        Guid userId,
        Guid taskId,
        Guid dependencyId,
        CancellationToken cancellationToken = default)
    {
        var dependency = await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                await GetEditableTaskAsync(userId, taskId, cancellationToken);

                var dependencies = await dependencyRepository.GetByTaskIdsAsync(
                    [taskId],
                    cancellationToken);
                var dependency = dependencies.FirstOrDefault(item => item.Id == dependencyId)
                    ?? throw new KeyNotFoundException("La dependencia no existe.");

                await RecordAsync(userId, dependency, added: false, cancellationToken);
                await dependencyRepository.RemoveAsync([dependency], cancellationToken);

                return dependency;
            },
            cancellationToken);

        await NotifyChangedAsync(userId, dependency);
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

        if (!access.CanContribute)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden modificar tareas.");
        }

        return await GetTaskAsync(userId, taskId, cancellationToken);
    }

    /// <summary>La dependencia queda en el historial de las dos tareas.</summary>
    private Task RecordAsync(
        Guid userId,
        TaskDependency dependency,
        bool added,
        CancellationToken cancellationToken)
    {
        var blocking = dependency.BlockingTask!;
        var blocked = dependency.BlockedTask!;

        TaskHistoryEntry CreateEntry(TaskItem task, TaskField field, TaskItem other)
        {
            var label = TaskSnapshot.GetLabel(other);
            var teamId = task.Project?.TeamId;

            return TaskHistoryEntry.Create(
                task.Id,
                userId,
                teamId,
                teamId,
                [added
                    ? new TaskFieldChange(field, null, label)
                    : new TaskFieldChange(field, label, null)]);
        }

        return historyRepository.AddAsync(
            [
                CreateEntry(blocked, TaskField.WaitsFor, blocking),
                CreateEntry(blocking, TaskField.Blocks, blocked)
            ],
            cancellationToken);
    }

    private async Task NotifyChangedAsync(Guid userId, TaskDependency dependency)
    {
        foreach (var task in new[] { dependency.BlockingTask!, dependency.BlockedTask! })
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

    /// <summary>
    /// Por ejemplo: "Se formaría un ciclo: "C" ya espera a "B" y "B" ya espera a "A"."
    /// </summary>
    private static string DescribeCycle(IReadOnlyList<TaskItem> path)
    {
        const int maxSteps = 4;

        static string GetName(TaskItem task) =>
            task.Identifier?.ToString() ?? $"'{task.Title.Value}'";

        // El camino va de la que bloquea a la que espera, y se lee mejor al revés.
        var tasks = path.Reverse().ToList();
        var steps = tasks
            .Zip(tasks.Skip(1), (waiting, blocking) =>
                $"{GetName(waiting)} ya espera a {GetName(blocking)}")
            .ToList();

        if (steps.Count > maxSteps)
        {
            return $"Se formaría un ciclo: {GetName(tasks[0])} ya espera a {GetName(tasks[^1])}, "
                + $"a través de otras {tasks.Count - 2} tareas.";
        }

        return steps.Count == 1
            ? $"Se formaría un ciclo: {steps[0]}."
            : $"Se formaría un ciclo: {string.Join(", ", steps.SkipLast(1))} y {steps[^1]}.";
    }

    private static TaskDependencyResponse MapToResponse(TaskDependency dependency, Guid taskId)
    {
        return dependency.BlockedTaskId == taskId
            ? new TaskDependencyResponse(
                dependency.Id,
                TaskDependencyType.WaitsFor,
                MapToResponse(dependency.BlockingTask!))
            : new TaskDependencyResponse(
                dependency.Id,
                TaskDependencyType.Blocks,
                MapToResponse(dependency.BlockedTask!));
    }

    private static RelatedTaskResponse MapToResponse(TaskItem task)
    {
        return new RelatedTaskResponse(
            Id: task.Id,
            Identifier: task.Identifier?.ToString(),
            Title: task.Title.Value,
            Status: task.Status,
            StatusName: TaskService.GetStatusName(task),
            StatusColor: TaskService.GetStatusColor(task),
            ProjectName: task.Project?.Name.Value,
            ProjectColor: task.Project?.Color,
            ParentTaskTitle: task.ParentTask?.Title.Value);
    }
}
