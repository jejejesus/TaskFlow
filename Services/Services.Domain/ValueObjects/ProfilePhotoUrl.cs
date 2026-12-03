namespace Services.Domain.ValueObjects;

public sealed record ProfilePhotoUrl
{
    public const int MaxLength = 2048;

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

    private static bool IsValidPhotoReference(string value)
    {
        // URL absoluta http/https.
        if (Uri.TryCreate(value, UriKind.Absolute, out var absoluteUri))
        {
            return absoluteUri.Scheme == Uri.UriSchemeHttp
                || absoluteUri.Scheme == Uri.UriSchemeHttps;
        }

        // Ruta relativa (p. ej. /uploads/foto.png).
        if (value.StartsWith('/'))
        {
            return !value.Contains("..", StringComparison.Ordinal);
        }

        return false;
    }

    public override string ToString() => Value;
}
