using Services.Application.DTOs.Dependencies;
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
