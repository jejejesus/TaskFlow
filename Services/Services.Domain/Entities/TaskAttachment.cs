namespace Services.Domain.Entities;

/// <summary>Archivo adjunto a una tarea.</summary>
public sealed class TaskAttachment
{
    public const int MaxNameLength = 200;
    public const int MaxPerTask = 20;

    public Guid Id { get; private set; }

    public Guid TaskId { get; private set; }

    /// <summary>Nombre original, con su extensión.</summary>
    public string Name { get; private set; } = null!;

    public Guid FileId { get; private set; }

    public StoredFile File { get; private set; } = null!;

    /// <summary>Versión reducida de una imagen. Es null si no se pudo crear o no es imagen.</summary>
    public Guid? PreviewFileId { get; private set; }

    public StoredFile? PreviewFile { get; private set; }

    public Guid UploadedByUserId { get; private set; }

    public User? UploadedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private TaskAttachment()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static TaskAttachment Create(
        string name,
        StoredFile file,
        StoredFile? previewFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.Length, MaxNameLength);
        ArgumentNullException.ThrowIfNull(file);

        return new TaskAttachment
        {
            Id = Guid.NewGuid(),
            TaskId = file.TaskId
                ?? throw new ArgumentException(
                    "El archivo no pertenece a una tarea.",
                    nameof(file)),
            Name = name,
            FileId = file.Id,
            File = file,
            PreviewFileId = previewFile?.Id,
            PreviewFile = previewFile,
            UploadedByUserId = file.UploadedByUserId,
            CreatedAt = file.CreatedAt
        };
    }
}
