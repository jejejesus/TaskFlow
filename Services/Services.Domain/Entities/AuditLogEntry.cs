using Services.Domain.Enums;

namespace Services.Domain.Entities;

public sealed class AuditLogEntry
{
    public const int MaxEntityTypeLength = 100;
    public const int MaxDescriptionLength = 500;
    public const int MaxMetadataLength = 2000;

    public Guid Id { get; private set; }

    public Guid? TeamId { get; private set; }

    public Guid ActorUserId { get; private set; }

    public AuditAction Action { get; private set; }

    public string EntityType { get; private set; } = null!;

    public Guid? EntityId { get; private set; }

    public string Description { get; private set; } = null!;

    public string? Metadata { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Team? Team { get; private set; }

    public User? Actor { get; private set; }

    private AuditLogEntry()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private AuditLogEntry(
        Guid actorUserId,
        AuditAction action,
        string entityType,
        Guid? entityId,
        string description,
        Guid? teamId,
        string? metadata,
        DateTimeOffset utcNow)
    {
        if (actorUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(actorUserId));
        }

        if (!Enum.IsDefined(action))
        {
            throw new ArgumentOutOfRangeException(
                nameof(action),
                "La acción de auditoría no es válida.");
        }

        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new ArgumentException(
                "El tipo de entidad es obligatorio.",
                nameof(entityType));
        }

        var normalizedEntityType = entityType.Trim();

        if (normalizedEntityType.Length > MaxEntityTypeLength)
        {
            throw new ArgumentException(
                $"El tipo de entidad no puede superar los {MaxEntityTypeLength} caracteres.",
                nameof(entityType));
        }

        Id = Guid.NewGuid();
        ActorUserId = actorUserId;
        Action = action;
        EntityType = normalizedEntityType;
        EntityId = entityId == Guid.Empty ? null : entityId;
        Description = NormalizeRequired(
            description,
            MaxDescriptionLength,
            "La descripción",
            nameof(description));
        TeamId = teamId == Guid.Empty ? null : teamId;
        Metadata = NormalizeMetadata(metadata);
        CreatedAt = utcNow;
    }

    public static AuditLogEntry Create(
        Guid actorUserId,
        AuditAction action,
        string entityType,
        string description,
        Guid? entityId = null,
        Guid? teamId = null,
        string? metadata = null,
        DateTimeOffset? utcNow = null)
    {
        return new AuditLogEntry(
            actorUserId,
            action,
            entityType,
            entityId,
            description,
            teamId,
            metadata,
            utcNow ?? DateTimeOffset.UtcNow);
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
                $"{fieldName} es obligatoria.",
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
                $"Los metadatos no pueden superar los {MaxMetadataLength} caracteres.",
                nameof(metadata));
        }

        return normalized;
    }
}
