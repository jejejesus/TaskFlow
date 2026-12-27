using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>
/// Archivo guardado en el almacenamiento. El contenido vive en el disco o en
/// el bucket, bajo <see cref="Key"/>; aquí solo están sus datos.
/// </summary>
public sealed class StoredFile
{
    public const int MaxKeyLength = 200;
    public const int MaxContentTypeLength = 100;

    public Guid Id { get; private set; }

    public string Key { get; private set; } = null!;

    public string ContentType { get; private set; } = null!;

    public long SizeBytes { get; private set; }

    public StoredFilePurpose Purpose { get; private set; }

    public Guid UploadedByUserId { get; private set; }

    /// <summary>
    /// Tarea que da acceso al archivo. Es null en las fotos de perfil, y también cuando la tarea
    /// se elimina: así nadie lo puede abrir, y la limpieza todavía encuentra su contenido.
    /// </summary>
    public Guid? TaskId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private StoredFile()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static StoredFile CreateProfilePhoto(
        Guid userId,
        string contentType,
        long sizeBytes,
        DateTimeOffset utcNow)
    {
        return Create(
            StoredFilePurpose.ProfilePhoto,
            "profile-photos",
            taskId: null,
            userId,
            contentType,
            sizeBytes,
            utcNow);
    }

    public static StoredFile CreateAttachment(
        Guid taskId,
        Guid userId,
        string contentType,
        long sizeBytes,
        DateTimeOffset utcNow)
    {
        return Create(
            StoredFilePurpose.Attachment,
            "attachments",
            taskId,
            userId,
            contentType,
            sizeBytes,
            utcNow);
    }

    public static StoredFile CreateAttachmentPreview(
        Guid taskId,
        Guid userId,
        string contentType,
        long sizeBytes,
        DateTimeOffset utcNow)
    {
        return Create(
            StoredFilePurpose.AttachmentPreview,
            "attachment-previews",
            taskId,
            userId,
            contentType,
            sizeBytes,
            utcNow);
    }

    public static StoredFile CreateCommentImage(
        Guid taskId,
        Guid userId,
        string contentType,
        long sizeBytes,
        DateTimeOffset utcNow)
    {
        return Create(
            StoredFilePurpose.CommentImage,
            "comment-images",
            taskId,
            userId,
            contentType,
            sizeBytes,
            utcNow);
    }

    private static StoredFile Create(
        StoredFilePurpose purpose,
        string folder,
        Guid? taskId,
        Guid userId,
        string contentType,
        long sizeBytes,
        DateTimeOffset utcNow)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador de la tarea es obligatorio.",
                nameof(taskId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizeBytes);

        return new StoredFile
        {
            Id = Guid.NewGuid(),
            // Clave aleatoria: no revela el nombre original ni a la persona.
            Key = $"{folder}/{Guid.NewGuid():N}",
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Purpose = purpose,
            UploadedByUserId = userId,
            TaskId = taskId,
            CreatedAt = utcNow
        };
    }
}
