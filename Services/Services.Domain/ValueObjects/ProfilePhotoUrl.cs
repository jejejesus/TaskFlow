namespace Services.Domain.ValueObjects;

public sealed record ProfilePhotoUrl
{
    public const int MaxLength = 2048;

    private const string StoredFilePrefix = "/media/";

    public string Value { get; }

    private ProfilePhotoUrl(string value)
    {
        Value = value;
    }

    public static ProfilePhotoUrl Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "La foto de perfil es obligatoria.",
                nameof(value));
        }

        var normalized = value.Trim();

        if (normalized.Length > MaxLength)
        {
            throw new ArgumentException(
                $"La foto de perfil no puede superar los {MaxLength} caracteres.",
                nameof(value));
        }

        if (!IsValidPhotoReference(normalized))
        {
            throw new ArgumentException(
                "La foto de perfil debe ser una URL http/https o una ruta válida.",
                nameof(value));
        }

        return new ProfilePhotoUrl(normalized);
    }

    /// <summary>Ruta con la que la web muestra un archivo guardado en TaskFlow.</summary>
    public static ProfilePhotoUrl ForStoredFile(Guid fileId)
    {
        return new ProfilePhotoUrl($"{StoredFilePrefix}{fileId:D}");
    }

    /// <summary>Archivo guardado al que apunta, o null si la foto es externa.</summary>
    public Guid? StoredFileId =>
        Value.StartsWith(StoredFilePrefix, StringComparison.Ordinal)
        && Guid.TryParseExact(Value[StoredFilePrefix.Length..], "D", out var id)
            ? id
            : null;

    private static bool IsValidPhotoReference(string value)
    {
        // Ruta relativa (p. ej. /media/...). Se revisa antes que la URL absoluta
        // porque en Linux .NET la interpreta como un archivo local. "//sitio" y
        // "/\sitio" se rechazan: el navegador los trata como otro sitio.
        if (value.StartsWith('/'))
        {
            return !value.StartsWith("//", StringComparison.Ordinal)
                && !value.StartsWith("/\\", StringComparison.Ordinal)
                && !value.Contains("..", StringComparison.Ordinal);
        }

        // URL absoluta http/https.
        return Uri.TryCreate(value, UriKind.Absolute, out var absoluteUri)
            && (absoluteUri.Scheme == Uri.UriSchemeHttp
                || absoluteUri.Scheme == Uri.UriSchemeHttps);
    }

    public override string ToString() => Value;
}
