using Services.Domain.Enums;

namespace Services.Domain.Entities;

public sealed class ActivityEvent
{
    public const int MaxMessageLength = 500;
    public const int MaxMetadataLength = 2000;

    public Guid Id { get; private set; }

    public Guid? TeamId { get; private set; }

    public Guid? ProjectId { get; private set; }

    public Guid? TaskId { get; private set; }

    public Guid ActorUserId { get; private set; }

    public ActivityEventType Type { get; private set; }

    public string Message { get; private set; } = null!;

    public string? Metadata { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Team? Team { get; private set; }

    public Project? Project { get; private set; }

    public TaskItem? Task { get; private set; }

    public User? Actor { get; private set; }

    private ActivityEvent()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private ActivityEvent(
        Guid actorUserId,
        ActivityEventType type,
        string message,
        Guid? teamId,
        Guid? projectId,
        Guid? taskId,
        string? metadata,
        DateTimeOffset utcNow)
    {
        if (actorUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(actorUserId));
        }

        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(
                nameof(type),
                "El tipo de evento de actividad no es válido.");
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException(
                "El mensaje del evento es obligatorio.",
                nameof(message));
        }

        var normalizedMessage = message.Trim();

        if (normalizedMessage.Length > MaxMessageLength)
        {
            throw new ArgumentException(
                $"El mensaje del evento no puede superar los {MaxMessageLength} caracteres.",
                nameof(message));
        }

        Id = Guid.NewGuid();
        ActorUserId = actorUserId;
        Type = type;
        Message = normalizedMessage;
        TeamId = NormalizeIdentifier(teamId);
        ProjectId = NormalizeIdentifier(projectId);
        TaskId = NormalizeIdentifier(taskId);
        Metadata = NormalizeMetadata(metadata);
        CreatedAt = utcNow;
    }

    public static ActivityEvent Create(
        Guid actorUserId,
        ActivityEventType type,
        string message,
        Guid? teamId = null,
        Guid? projectId = null,
        Guid? taskId = null,
        string? metadata = null,
        DateTimeOffset? utcNow = null)
    {
        return new ActivityEvent(
            actorUserId,
            type,
            message,
            teamId,
            projectId,
            taskId,
            metadata,
            utcNow ?? DateTimeOffset.UtcNow);
    }

    private static Guid? NormalizeIdentifier(Guid? value)
    {
        return value == Guid.Empty ? null : value;
    }

    private static string? NormalizeMetadata(string? metadata)
    {
        if (string.IsNullOrWhiteSpace(metadata))
        {
            return null;
        }

        var normalized = metadata.Trim();

        if (normalized.Length > MaxMetadataLength)
        {
            throw new ArgumentException(
                $"Los metadatos del evento no pueden superar los {MaxMetadataLength} caracteres.",
                nameof(metadata));
        }

        return normalized;
    }
}
