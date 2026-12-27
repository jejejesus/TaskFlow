using Services.Domain.Enums;

namespace Services.Application.DTOs.DueReminders;

/// <summary>Responsable de una tarea sin terminar cuya fecha límite está cerca.</summary>
/// <param name="SentKinds">Avisos que ya recibió por esta misma fecha.</param>
public sealed record DueReminderCandidate(
    Guid TaskId,
    string TaskTitle,
    Guid? ProjectId,
    Guid? TeamId,
    DateTimeOffset DueDate,
    Guid UserId,
    string? TimeZone,
    IReadOnlyCollection<DueReminderKind> SentKinds);
