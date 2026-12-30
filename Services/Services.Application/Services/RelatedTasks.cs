using Services.Application.DTOs.Dependencies;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

/// <summary>Lo que comparten las dependencias y los vínculos entre tareas.</summary>
internal static class RelatedTasks
{
    public const int MaxCandidates = 20;

    private const int MaxSearchLength = 200;

    public static string? NormalizeSearch(string? search)
    {
        var text = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        if (text?.Length > MaxSearchLength)
        {
            throw new ValidationException(
                $"La búsqueda no puede superar los {MaxSearchLength} caracteres.");
        }

        return text;
    }

    /// <summary>Entrada del historial de una tarea al agregar o quitar su relación con otra.</summary>
    public static TaskHistoryEntry CreateHistoryEntry(
        Guid userId,
        TaskItem task,
        TaskField field,
        TaskItem other,
        bool added)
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

    /// <summary>
    /// Dependencias y vínculos entre estas tareas y las demás, también las de la papelera. No
    /// incluye los que tienen entre ellas.
    /// </summary>
    public static async Task<IReadOnlyList<TaskRelation>> GetRelationsAsync(
        ITaskDependencyRepository? dependencyRepository,
        ITaskLinkRepository? linkRepository,
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken)
    {
        var relations = new List<TaskRelation>();

        if (dependencyRepository is not null)
        {
            var dependencies = await dependencyRepository.GetByTaskIdsAsync(
                taskIds,
                includeTrash: true,
                cancellationToken);

            relations.AddRange(dependencies
                .Where(item => taskIds.Contains(item.BlockingTaskId)
                    != taskIds.Contains(item.BlockedTaskId))
                .Select(item => taskIds.Contains(item.BlockedTaskId)
                    ? new TaskRelation(
                        item.BlockedTaskId,
                        TaskField.WaitsFor,
                        item.BlockingTask!,
                        TaskField.Blocks,
                        Dependency: item)
                    : new TaskRelation(
                        item.BlockingTaskId,
                        TaskField.Blocks,
                        item.BlockedTask!,
                        TaskField.WaitsFor,
                        Dependency: item)));
        }

        if (linkRepository is not null)
        {
            var links = await linkRepository.GetByTaskIdsAsync(
                taskIds,
                includeTrash: true,
                cancellationToken);

            relations.AddRange(links
                .Where(link => taskIds.Contains(link.TaskId)
                    != taskIds.Contains(link.OtherTaskId))
                .Select(link =>
                {
                    var taskId = taskIds.Contains(link.TaskId) ? link.TaskId : link.OtherTaskId;
                    var other = link.GetOther(taskId);

                    return new TaskRelation(
                        taskId,
                        link.GetField(taskId),
                        other,
                        link.GetField(other.Id),
                        Link: link);
                }));
        }

        return relations;
    }

    /// <summary>
    /// Entradas en el historial de las otras tareas, porque aparecieron o desaparecieron las
    /// relaciones con estas. <paramref name="labels"/> tiene el nombre de cada una de estas.
    /// </summary>
    public static List<TaskHistoryEntry> CreateHistoryEntries(
        Guid userId,
        IEnumerable<TaskRelation> relations,
        IReadOnlyDictionary<Guid, string> labels,
        bool added)
    {
        return relations
            .GroupBy(relation => relation.Other)
            .Select(group =>
            {
                var teamId = group.Key.Project?.TeamId;

                return TaskHistoryEntry.Create(
                    group.Key.Id,
                    userId,
                    teamId,
                    teamId,
                    CreateChanges(
                        group.Select(relation => (relation.OtherField, labels[relation.TaskId])),
                        added));
            })
            .ToList();
    }

    /// <summary>Un cambio por campo, con todas las tareas que se agregaron o se quitaron.</summary>
    public static List<TaskFieldChange> CreateChanges(
        IEnumerable<(TaskField Field, string Label)> relations,
        bool added)
    {
        return relations
            .GroupBy(item => item.Field, item => item.Label)
            .Select(group =>
            {
                var labels = string.Join(", ", group);

                return added
                    ? new TaskFieldChange(group.Key, null, labels)
                    : new TaskFieldChange(group.Key, labels, null);
            })
            .ToList();
    }

    public static RelatedTaskResponse MapToResponse(TaskItem task)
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

/// <summary>
/// Una dependencia o un vínculo de la tarea <paramref name="TaskId"/> con otra, y cómo se llama en
/// el historial de cada una.
/// </summary>
internal sealed record TaskRelation(
    Guid TaskId,
    TaskField Field,
    TaskItem Other,
    TaskField OtherField,
    TaskDependency? Dependency = null,
    TaskLink? Link = null);
