namespace Services.Domain.Entities;

/// <summary>
/// Un paso de una lista de verificación. No tiene responsable ni fecha: si los necesita, debe ser
/// una subtarea.
/// </summary>
public sealed class ChecklistItem
{
    public const int MaxPerChecklist = 100;
    public const int MaxTextLength = 500;

    public Guid Id { get; private set; }

    public Guid ChecklistId { get; private set; }

    public string Text { get; private set; } = null!;

    public bool IsCompleted { get; private set; }

    /// <summary>Lugar dentro de su lista, desde 0.</summary>
    public int Position { get; private set; }

    private ChecklistItem()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    internal ChecklistItem(Guid checklistId, string text, int position)
    {
        Id = Guid.NewGuid();
        ChecklistId = checklistId;
        Position = position;
        Edit(text);
    }

    public void Edit(string text)
    {
        Text = NormalizeText(text, MaxTextLength, "El texto del elemento");
    }

    public void SetCompleted(bool isCompleted)
    {
        IsCompleted = isCompleted;
    }

    internal void MoveTo(int position)
    {
        Position = position;
    }

    internal static string NormalizeText(string? text, int maxLength, string fieldName)
    {
        var normalized = text?.Trim();

        if (string.IsNullOrEmpty(normalized))
        {
            throw new ArgumentException($"{fieldName} es obligatorio.");
        }

        if (normalized.Length > maxLength)
        {
            throw new ArgumentException(
                $"{fieldName} no puede superar los {maxLength} caracteres.");
        }

        return normalized;
    }
}
