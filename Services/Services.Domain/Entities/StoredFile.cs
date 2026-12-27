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
            Key = $"profile-photos/{Guid.NewGuid():N}",
            ContentType = contentType,
            SizeBytes = sizeBytes,
            Purpose = StoredFilePurpose.ProfilePhoto,
            UploadedByUserId = userId,
            CreatedAt = utcNow
        };
    }
}
