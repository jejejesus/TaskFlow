namespace Services.Domain.ValueObjects;

public sealed record TeamName
{
    public const int MaxLength = 100;

    public string Value { get; }

    private TeamName(string value)
    {
        Value = value;
    }

    public static TeamName Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "El nombre del equipo es obligatorio.",
                nameof(value));
        }

        var normalized = value.Trim();

        if (normalized.Length > MaxLength)
        {
            throw new ArgumentException(
                $"El nombre del equipo no puede superar los {MaxLength} caracteres.",
                nameof(value));
        }

        return new TeamName(normalized);
    }

    public override string ToString() => Value;
}
