using Services.Domain.Enums;

namespace Services.Domain.Entities;

public sealed class Notification
{
    public const int MaxTitleLength = 200;
    public const int MaxMessageLength = 1000;

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public NotificationType Type { get; private set; }

    public string Title { get; private set; } = null!;

    public string Message { get; private set; } = null!;

    public Guid? ActorUserId { get; private set; }

    public Guid? TeamId { get; private set; }

    public Guid? ProjectId { get; private set; }

    public Guid? TaskId { get; private set; }

    public bool IsRead { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? ReadAt { get; private set; }

    public User? User { get; private set; }

    public User? Actor { get; private set; }

    public Team? Team { get; private set; }

    public Project? Project { get; private set; }

    public TaskItem? Task { get; private set; }

    private Notification()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private Notification(
        Guid userId,
        NotificationType type,
        string title,
        string message,
        Guid? actorUserId,
        Guid? teamId,
        Guid? projectId,
        Guid? taskId,
        DateTimeOffset utcNow)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del destinatario es obligatorio.",
                nameof(userId));
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(
                nameof(type),
                "El tipo de notificación no es válido.");
        }

        Title = NormalizeRequired(
            title,
            MaxTitleLength,
            "El título de la notificación",
            nameof(title));

        Message = NormalizeRequired(
            message,
            MaxMessageLength,
            "El mensaje de la notificación",
            nameof(message));

        Id = Guid.NewGuid();
        UserId = userId;
        Type = type;
        ActorUserId = NormalizeIdentifier(actorUserId);
        TeamId = NormalizeIdentifier(teamId);
        ProjectId = NormalizeIdentifier(projectId);
        TaskId = NormalizeIdentifier(taskId);
        IsRead = false;
        CreatedAt = utcNow;
    }

    public static Notification Create(
        Guid userId,
        NotificationType type,
        string title,
        string message,
        Guid? actorUserId = null,
        Guid? teamId = null,
        Guid? projectId = null,
        Guid? taskId = null,
        DateTimeOffset? utcNow = null)
    {
        return new Notification(
            userId,
            type,
            title,
            message,
            actorUserId,
            teamId,
            projectId,
            taskId,
            utcNow ?? DateTimeOffset.UtcNow);
    }

    public bool MarkAsRead(DateTimeOffset? utcNow = null)
    {
        if (IsRead)
        {
            return false;
        }

        IsRead = true;
        ReadAt = utcNow ?? DateTimeOffset.UtcNow;

        return true;
    }

    private static string NormalizeRequired(
        string value,
        int maxLength,
        string fieldName,
        string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{fieldName} es obligatorio.",
                parameterName);
        }

        var normalized = value.Trim();

        if (normalized.Length > maxLength)
        {
            throw new ArgumentException(
                $"{fieldName} no puede superar los {maxLength} caracteres.",
                parameterName);
        }

        return normalized;
    }

    private static Guid? NormalizeIdentifier(Guid? value)
    {
        return value == Guid.Empty ? null : value;
    }
}
