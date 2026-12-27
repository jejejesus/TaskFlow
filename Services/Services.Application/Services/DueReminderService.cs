using System.Globalization;
using Services.Application.DTOs.DueReminders;
using Services.Application.DTOs.Notifications;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class DueReminderService(
    IDueReminderRepository reminderRepository,
    ITaskRepository taskRepository,
    INotificationService notificationService,
    TimeProvider timeProvider
) : IDueReminderService
{
    private static readonly CultureInfo Spanish = CultureInfo.GetCultureInfo("es-MX");

    public async Task<IReadOnlyList<Guid>> GetPendingTaskIdsAsync(
        CancellationToken cancellationToken = default)
    {
        var pending = await GetPendingAsync(taskId: null, cancellationToken);

        return pending
            .Select(item => item.Candidate.TaskId)
            .Distinct()
            .ToList();
    }

    public async Task<int> SendAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var count = await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                var pending = await GetPendingAsync(taskId, cancellationToken);

                await reminderRepository.AddRangeAsync(
                    pending
                        .Select(item => TaskDueReminder.Create(
                            taskId,
                            item.Candidate.UserId,
                            item.Candidate.DueDate,
                            item.Kind,
                            timeProvider.GetUtcNow()))
                        .ToList(),
                    cancellationToken);

                // El día depende de la zona horaria, así que puede no ser el mismo para todos.
                foreach (var group in pending.GroupBy(item => (item.Kind, item.LocalDate)))
                {
                    await notificationService.AddAsync(
                        group.Select(item => item.Candidate.UserId).ToList(),
                        CreateContent(
                            group.First().Candidate,
                            group.Key.Kind,
                            group.Key.LocalDate),
                        cancellationToken);
                }

                return pending.Count;
            },
            cancellationToken);

        notificationService.SendEmails();

        return count;
    }

    private async Task<IReadOnlyList<PendingReminder>> GetPendingAsync(
        Guid? taskId,
        CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();

        // Un día más en cada extremo cubre todas las zonas horarias.
        var candidates = await reminderRepository.GetCandidatesAsync(
            utcNow.AddDays(-TaskDueReminder.OverdueDays - 1),
            utcNow.AddDays(TaskDueReminder.SoonDays + 1),
            taskId,
            cancellationToken);
        var pending = new List<PendingReminder>();

        foreach (var candidate in candidates)
        {
            var timeZone = GetTimeZone(candidate.TimeZone);

            if (TaskDueReminder.GetDueKind(candidate.DueDate, utcNow, timeZone)
                    is DueReminderKind kind
                && !candidate.SentKinds.Contains(kind))
            {
                pending.Add(new PendingReminder(
                    candidate,
                    kind,
                    TaskDueReminder.GetLocalDate(candidate.DueDate, timeZone)));
            }
        }

        return pending;
    }

    /// <summary>
    /// Usa UTC si la zona no se conoce. En América, la medianoche local cae en el mismo día UTC,
    /// así que la fecha es correcta y solo cambia la hora del aviso.
    /// </summary>
    private static TimeZoneInfo GetTimeZone(string? id)
    {
        return id is not null && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var timeZone)
            ? timeZone
            : TimeZoneInfo.Utc;
    }

    private static NewNotification CreateContent(
        DueReminderCandidate task,
        DueReminderKind kind,
        DateOnly dueDate)
    {
        var (title, verb) = kind == DueReminderKind.Overdue
            ? ("Tarea vencida", "venció")
            : ("Tarea por vencer", "vence");
        var date = dueDate.ToString("d 'de' MMMM", Spanish);

        return new NewNotification(
            Type: NotificationType.TaskDue,
            Title: title,
            Message: $"La tarea '{task.TaskTitle}' {verb} el {date}.",
            TeamId: task.TeamId,
            ProjectId: task.ProjectId,
            TaskId: task.TaskId);
    }

    private sealed record PendingReminder(
        DueReminderCandidate Candidate,
        DueReminderKind Kind,
        DateOnly LocalDate);
}
