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

    public async Task<IReadOnlyList<TaskDependencyResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        await GetTaskAsync(userId, taskId, cancellationToken);

        var dependencies = await dependencyRepository.GetByTaskIdsAsync(
            [taskId],
            cancellationToken: cancellationToken);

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
        var text = RelatedTasks.NormalizeSearch(search);
        var task = await GetTaskAsync(userId, taskId, cancellationToken);
        var candidates = await dependencyRepository.SearchCandidatesAsync(
            task,
            text,
            RelatedTasks.MaxCandidates,
            cancellationToken);

        return candidates.Select(RelatedTasks.MapToResponse).ToList();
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

        ProjectAccess.EnsureIsActive(other.Project?.Status);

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
            cancellationToken: cancellationToken);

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

        while (await dependencyRepository.FindPathAsync(
            blocked.Id,
            blocking.Id,
            cancellationToken) is { Count: > 0 } path)
        {
            if (!path.Any(item => item.IsInTrash))
            {
                throw new ValidationException(DescribeCycle(path));
            }

            await RemoveFromTrashAsync(userId, path, cancellationToken);
        }

        var dependency = TaskDependency.Create(blocking, blocked);

        await dependencyRepository.AddAsync(dependency, cancellationToken);
        await RecordAsync(userId, dependency, added: true, cancellationToken);

        return dependency;
    }

    /// <summary>
    /// Quita las dependencias del camino que tienen una tarea en la papelera: nadie las ve ni las
    /// puede quitar, y al restaurar la tarea se formaría el ciclo.
    /// </summary>
    private async Task RemoveFromTrashAsync(
        Guid userId,
        IReadOnlyList<TaskItem> path,
        CancellationToken cancellationToken)
    {
        var steps = path.Zip(path.Skip(1), (first, second) => (first.Id, second.Id)).ToHashSet();
        var hidden = (await dependencyRepository.GetByTaskIdsAsync(
                path.Where(item => item.IsInTrash).Select(item => item.Id).ToList(),
                includeTrash: true,
                cancellationToken))
            .Where(item => steps.Contains((item.BlockingTaskId, item.BlockedTaskId)))
            .ToList();

        foreach (var dependency in hidden)
        {
            await RecordAsync(userId, dependency, added: false, cancellationToken);
        }

        await dependencyRepository.RemoveAsync(hidden, cancellationToken);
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
                    cancellationToken: cancellationToken);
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

        ProjectAccess.EnsureIsActive(access.ProjectStatus);

        if (!access.CanContribute)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden modificar tareas.");
        }

        return await GetTaskAsync(userId, taskId, cancellationToken);
    }

    /// <summary>
    /// La dependencia queda en el historial de las dos tareas, salvo en el de la que ya no la veía
    /// porque la otra está en la papelera.
    /// </summary>
    private Task RecordAsync(
        Guid userId,
        TaskDependency dependency,
        bool added,
        CancellationToken cancellationToken)
    {
        var blocking = dependency.BlockingTask!;
        var blocked = dependency.BlockedTask!;

        return historyRepository.AddAsync(
            new[]
            {
                (Task: blocked, Field: TaskField.WaitsFor, Other: blocking),
                (Task: blocking, Field: TaskField.Blocks, Other: blocked)
            }
                .Where(item => !item.Other.IsInTrash)
                .Select(item => RelatedTasks.CreateHistoryEntry(
                    userId, item.Task, item.Field, item.Other, added))
                .ToList(),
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
                RelatedTasks.MapToResponse(dependency.BlockingTask!))
            : new TaskDependencyResponse(
                dependency.Id,
                TaskDependencyType.Blocks,
                RelatedTasks.MapToResponse(dependency.BlockedTask!));
    }
}
