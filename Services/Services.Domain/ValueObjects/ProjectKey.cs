using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Services.Domain.ValueObjects;

/// <summary>Clave corta de un proyecto, con la que empiezan los identificadores de sus tareas.</summary>
public sealed partial record ProjectKey
{
    public const int MaxLength = 10;

    /// <summary>Sugerencia para un nombre sin letras utilizables.</summary>
    public const string Fallback = "PROY";

    private const int MaxInitials = 5;
    private const int SingleWordLength = 3;

    public string Value { get; }

    private ProjectKey(string value)
    {
        Value = value;
    }

    public static ProjectKey Create(string value)
    {
        var normalized = (value ?? string.Empty).Trim().ToUpperInvariant();

        if (!KeyPattern().IsMatch(normalized))
        {
            throw new ArgumentException(
                $"La clave debe tener de 2 a {MaxLength} letras de la A a la Z o números, y empezar con letra.",
                nameof(value));
        }

        return new ProjectKey(normalized);
    }

    /// <summary>
    /// Usa las iniciales del nombre o, si es una sola palabra, sus primeras letras. Si la clave ya
    /// está en uso, le agrega un número. La migración AddTaskIdentifiers repite estas reglas en SQL.
    /// </summary>
    public static ProjectKey Suggest(string name, IReadOnlySet<string>? usedKeys = null)
    {
        var suggestion = SuggestValue(name);
        var candidate = suggestion;

        for (var number = 2; usedKeys?.Contains(candidate) == true; number++)
        {
            candidate = $"{suggestion}{number}";
        }

        return new ProjectKey(candidate);
    }

    private static string SuggestValue(string name)
    {
        var words = WordPattern()
            .Matches(RemoveAccents(name).ToUpperInvariant())
            .Select(match => match.Value)
            .ToList();
        var initials = TakeKey(string.Concat(words.Select(word => word[0])), MaxInitials);

        if (words.Count > 1 && initials.Length > 1)
        {
            return initials;
        }

        var letters = TakeKey(string.Concat(words), SingleWordLength);

        return letters.Length > 1 ? letters : Fallback;
    }

    /// <summary>Una clave no puede empezar con número.</summary>
    private static string TakeKey(string text, int length)
    {
        var start = text.TrimStart('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');

        return start[..Math.Min(start.Length, length)];
    }

    private static string RemoveAccents(string text)
    {
        return string.Concat(text
            .Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character)
                != UnicodeCategory.NonSpacingMark));
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[A-Z][A-Z0-9]{1,9}\z")]
    private static partial Regex KeyPattern();

    [GeneratedRegex("[A-Z0-9]+")]
    private static partial Regex WordPattern();
}
