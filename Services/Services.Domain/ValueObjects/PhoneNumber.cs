using System.Text;

namespace Services.Domain.ValueObjects;

public sealed record PhoneNumber
{
    public const int MinDigits = 7;
    public const int MaxDigits = 15;
    public const int MaxLength = 16;

    public string Value { get; }

    private PhoneNumber(string value)
    {
        Value = value;
    }

    public static PhoneNumber Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "El número de teléfono es obligatorio.",
                nameof(value));
        }

        var trimmed = value.Trim();

        if (trimmed.Any(char.IsLetter))
        {
            throw new ArgumentException(
                "El número de teléfono no tiene un formato válido.",
                nameof(value));
        }

        var hasLeadingPlus = trimmed.StartsWith('+');
        var body = hasLeadingPlus ? trimmed[1..] : trimmed;

        var digits = new StringBuilder(body.Length);

        foreach (var c in body)
        {
            if (char.IsDigit(c))
            {
                digits.Append(c);
            }
            else if (c is ' ' or '-' or '.' or '(' or ')')
            {
                // Separadores permitidos, se ignoran al normalizar.
            }
            else
            {
                throw new ArgumentException(
                    "El número de teléfono no tiene un formato válido.",
                    nameof(value));
            }
        }

        if (digits.Length < MinDigits || digits.Length > MaxDigits)
        {
            throw new ArgumentException(
                $"El número de teléfono debe tener entre {MinDigits} y {MaxDigits} dígitos.",
                nameof(value));
        }

        var normalized = (hasLeadingPlus ? "+" : string.Empty) + digits;

        if (normalized.Length > MaxLength)
        {
            throw new ArgumentException(
                $"El número de teléfono no puede superar los {MaxLength} caracteres.",
                nameof(value));
        }

        return new PhoneNumber(normalized);
    }

    public override string ToString() => Value;
}
