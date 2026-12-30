using Services.Domain.Entities;
using Services.Domain.Enums;
using System.Globalization;

namespace Services.Application.Services;

/// <summary>
/// Los datos de una tarea en un momento, para guardar en el historial lo que cambió. Un campo nuevo
/// solo se agrega a <see cref="TaskField"/> y aquí. Las dependencias y los campos personalizados se
/// guardan aparte.
/// </summary>
internal sealed class TaskSnapshot
{
    private readonly Dictionary<TaskField, FieldValue> _values;

    private TaskSnapshot(TaskItem task)
    {
        TaskId = task.Id;
        TeamId = task.Project?.TeamId;
        Label = GetLabel(task);
        _values = new()
        {
            [TaskField.Title] = FromText(task.Title.Value),
            [TaskField.Description] = FromText(task.Description?.Value),
            [TaskField.Status] = FromText(TaskService.GetStatusName(task)),
            [TaskField.Priority] = FromText(
                ((int)task.Priority).ToString(CultureInfo.InvariantCulture)),
            [TaskField.DueDate] = new(
                task.DueDate?.UtcTicks,
                task.DueDate?.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)),
            [TaskField.Project] = new(task.ProjectId, task.Project?.Name.Value),
            [TaskField.List] = new(task.ListId, task.List?.Name),
            [TaskField.ParentTask] = new(
                task.ParentTaskId,
                task.ParentTask is null ? null : GetLabel(task.ParentTask)),
            [TaskField.Assignees] = new(
                string.Join(',', task.Assignees.Select(item => item.UserId).Order()),
                task.Assignees.Count == 0
                    ? null
                    : string.Join(", ", task.Assignees
                        .Select(TaskService.GetAssigneeName)
                        .Order(StringComparer.CurrentCultureIgnoreCase)))
        };
    }

    public Guid TaskId { get; }

    public Guid? TeamId { get; }

    /// <summary>Cómo se nombra la tarea en el historial de otra.</summary>
    public string Label { get; }

    public static TaskSnapshot Of(TaskItem task)
    {
        return new TaskSnapshot(task);
    }

    /// <summary>Por ejemplo, "WEB-42 Publicar el sitio".</summary>
    public static string GetLabel(TaskItem task)
    {
        return task.Identifier is null
            ? task.Title.Value
            : $"{task.Identifier} {task.Title.Value}";
    }

    /// <summary>Lo que cambió hasta <paramref name="after"/>, o null si no cambió nada.</summary>
    public TaskHistoryEntry? CreateEntry(
        TaskItem after,
        Guid userId,
        IEnumerable<TaskFieldChange>? otherChanges = null)
    {
        var current = new TaskSnapshot(after);
        var changes = _values
            .Where(item => !Equals(item.Value.Key, current._values[item.Key].Key))
            .Select(item => new TaskFieldChange(
                item.Key,
                item.Value.Text,
                current._values[item.Key].Text))
            .Concat(otherChanges ?? [])
            .ToList();

        return changes.Count == 0
            ? null
            : TaskHistoryEntry.Create(TaskId, userId, TeamId, current.TeamId, changes);
    }

    private static FieldValue FromText(string? text)
    {
        return new FieldValue(text, text);
    }

    /// <summary>Se compara la llave, porque dos proyectos distintos pueden llamarse igual.</summary>
    private readonly record struct FieldValue(object? Key, string? Text);
}
