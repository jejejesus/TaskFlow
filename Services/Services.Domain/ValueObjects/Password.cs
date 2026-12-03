namespace Services.Domain.ValueObjects;

/// <summary>
/// Contraseña en texto plano. Es un value object transitorio de validación;
/// nunca se persiste. El hash se genera en infraestructura (IPasswordHasher).
/// </summary>
public sealed record Password
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public string Value { get; }

    private Password(string value)
    {
        Value = value;
    }

    public static Password Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "La contraseña es obligatoria.",
                nameof(value));
        }

        if (value.Length < MinLength)
        {
            throw new ArgumentException(
                $"La contraseña debe tener al menos {MinLength} caracteres.",
                nameof(value));
        }

        if (value.Length > MaxLength)
        {
            throw new ArgumentException(
                $"La contraseña no puede superar los {MaxLength} caracteres.",
                nameof(value));
        }

        var hasUppercase = false;
        var hasLowercase = false;
        var hasDigit = false;
        var hasNonAlphanumeric = false;

        foreach (var c in value)
        {
            if (char.IsUpper(c))
            {
                hasUppercase = true;
            }
            else if (char.IsLower(c))
            {
                hasLowercase = true;
            }
            else if (char.IsDigit(c))
            {
                hasDigit = true;
            }
            else if (!char.IsWhiteSpace(c))
            {
                hasNonAlphanumeric = true;
            }
        }

        if (!hasUppercase)
        {
            throw new ArgumentException(
                "La contraseña debe contener al menos una letra mayúscula.",
                nameof(value));
        }

        if (!hasLowercase)
        {
            throw new ArgumentException(
                "La contraseña debe contener al menos una letra minúscula.",
                nameof(value));
        }

        if (!hasDigit)
        {
            throw new ArgumentException(
                "La contraseña debe contener al menos un número.",
                nameof(value));
        }

        if (!hasNonAlphanumeric)
        {
            throw new ArgumentException(
                "La contraseña debe contener al menos un carácter no alfanumérico.",
                nameof(value));
        }

        return new Password(value);
    }

    public override string ToString() => "[REDACTED]";
}
