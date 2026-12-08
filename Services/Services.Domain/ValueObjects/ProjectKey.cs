using System.Text.RegularExpressions;

namespace Services.Domain.ValueObjects;

public sealed record ProjectKey
{
    public const int MinLength = 2;
    public const int MaxLength = 10;
    public const int GeneratedLength = 6;

    private static readonly Regex Pattern = new(
        "^[A-Z][A-Z0-9]*$",
        RegexOptions.Compiled);

    public string Value { get; }

    private ProjectKey(string value)
    {
        Value = value;
    }

    public static ProjectKey Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "La clave del proyecto es obligatoria.",
                nameof(value));
        }

        var normalized = value.Trim().ToUpperInvariant();

        if (normalized.Length < MinLength || normalized.Length > MaxLength)
        {
            throw new ArgumentException(
                $"La clave del proyecto debe tener entre {MinLength} y {MaxLength} caracteres.",
                nameof(value));
        }

        if (!Pattern.IsMatch(normalized))
        {
            throw new ArgumentException(
                "La clave del proyecto debe comenzar con una letra y contener solo letras y números.",
                nameof(value));
        }

        return new ProjectKey(normalized);
    }

    public static ProjectKey FromName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Create("PROJ");
        }

        var characters = name
            .Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant)
            .ToArray();

        if (characters.Length == 0)
        {
            return Create("PROJ");
        }

        var candidate = new string(characters);

        if (!char.IsLetter(candidate[0]))
        {
            candidate = $"P{candidate}";
        }

        if (candidate.Length < MinLength)
        {
            candidate = candidate.PadRight(MinLength, 'X');
        }

        if (candidate.Length > GeneratedLength)
        {
            candidate = candidate[..GeneratedLength];
        }

        return Create(candidate);
    }

    public override string ToString() => Value;
}
