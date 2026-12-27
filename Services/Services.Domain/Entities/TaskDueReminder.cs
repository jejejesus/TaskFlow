using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>
/// Aviso de fecha límite que ya recibió una persona. Se conserva aunque elimine la notificación,
/// para no repetirlo. Si la fecha cambia, los avisos de la nueva son otros.
/// </summary>
public sealed class TaskDueReminder
{
    /// <summary>Días de anticipación, los mismos con los que la web destaca una tarea.</summary>
    public const int SoonDays = 2;

    /// <summary>Días que se sigue avisando de una tarea vencida, por si la API estuvo apagada.</summary>
    public const int OverdueDays = 2;

    /// <summary>Hora local desde la que se avisa.</summary>
    public const int StartHour = 8;

    public Guid TaskId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTimeOffset DueDate { get; private set; }

    public DueReminderKind Kind { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private TaskDueReminder()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static TaskDueReminder Create(
        Guid taskId,
        Guid userId,
        DateTimeOffset dueDate,
        DueReminderKind kind,
        DateTimeOffset utcNow)
    {
        return new TaskDueReminder
        {
            TaskId = taskId,
            UserId = userId,
            DueDate = dueDate,
            Kind = kind,
            CreatedAt = utcNow
        };
    }

    /// <summary>
    /// Indica qué aviso toca ahora, según el día en la zona horaria de la persona. Devuelve null
    /// si no toca ninguno.
    /// </summary>
    public static DueReminderKind? GetDueKind(
        DateTimeOffset dueDate,
        DateTimeOffset utcNow,
        TimeZoneInfo timeZone)
    {
        var now = TimeZoneInfo.ConvertTime(utcNow, timeZone);

        if (now.Hour < StartHour)
        {
            return null;
        }

        var daysLeft = GetLocalDate(dueDate, timeZone).DayNumber
            - DateOnly.FromDateTime(now.DateTime).DayNumber;

        return daysLeft switch
        {
            >= 0 and <= SoonDays => DueReminderKind.Soon,
            < 0 and >= -OverdueDays => DueReminderKind.Overdue,
            _ => null
        };
    }

    public static DateOnly GetLocalDate(DateTimeOffset date, TimeZoneInfo timeZone)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(date, timeZone).DateTime);
    }
}
