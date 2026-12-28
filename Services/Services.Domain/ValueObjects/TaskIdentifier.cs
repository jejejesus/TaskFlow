using System.Globalization;
using System.Text.RegularExpressions;

namespace Services.Domain.ValueObjects;

/// <summary>Clave del proyecto y número de la tarea, por ejemplo WEB-42.</summary>
public sealed partial record TaskIdentifier(string ProjectKey, int Number)
{
    /// <summary>Lee un identificador completo, en mayúsculas o minúsculas.</summary>
    public static TaskIdentifier? Parse(string? text)
    {
        var match = IdentifierPattern().Match((text ?? string.Empty).Trim().ToUpperInvariant());

        return match.Success
            ? new TaskIdentifier(
                match.Groups[1].Value,
                int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture))
            : null;
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{ProjectKey}-{Number}");

    [GeneratedRegex(@"^([A-Z][A-Z0-9]{1,9})-([1-9][0-9]{0,8})\z")]
    private static partial Regex IdentifierPattern();
}
