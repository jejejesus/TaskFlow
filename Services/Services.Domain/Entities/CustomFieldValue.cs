using System.Globalization;
using Services.Domain.Enums;

namespace Services.Domain.Entities;

/// <summary>
/// Valor de un campo personalizado en una tarea. Cada tipo usa su propia columna, para poder
/// filtrar y ordenar por él. Un campo vacío, o una casilla sin marcar, no guarda nada.
/// </summary>
public sealed class CustomFieldValue
{
    public const int MaxTextLength = 500;
    public const int MaxLinkLength = 2000;
    public const int NumberDecimals = 4;

    /// <summary>
    /// Los números deben ser menores. Con sus decimales suman 15 dígitos, los que JavaScript
    /// representa sin perder precisión.
    /// </summary>
    public const decimal NumberLimit = 100_000_000_000m;

    public Guid TaskId { get; private set; }

    public Guid FieldId { get; private set; }

    public CustomField Field { get; private set; } = null!;

    /// <summary>También guarda los enlaces.</summary>
    public string? Text { get; private set; }

    public decimal? Number { get; private set; }

    public DateOnly? Date { get; private set; }

    public bool? Checked { get; private set; }

    public Guid? OptionId { get; private set; }

    public CustomFieldOption? Option { get; private set; }

    public Guid? UserId { get; private set; }

    public User? User { get; private set; }

    /// <summary>El valor, del mismo tipo que recibe <see cref="Create"/>.</summary>
    public object Content => Field.Type switch
    {
        CustomFieldType.Number => Number!.Value,
        CustomFieldType.Date => Date!.Value,
        CustomFieldType.Checkbox => true,
        CustomFieldType.List => Option!,
        CustomFieldType.Person => User!,
        _ => Text!
    };

    private CustomFieldValue()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    /// <summary>
    /// <paramref name="value"/> es un <see cref="string"/>, <see cref="decimal"/>,
    /// <see cref="DateOnly"/>, true, <see cref="CustomFieldOption"/> o
    /// <see cref="Entities.User"/>, según el tipo del campo.
    /// </summary>
    public static CustomFieldValue Create(Guid taskId, CustomField field, object value)
    {
        ArgumentNullException.ThrowIfNull(field);

        if (taskId == Guid.Empty)
        {
            throw new ArgumentException("El identificador de la tarea es obligatorio.");
        }

        var item = new CustomFieldValue
        {
            TaskId = taskId,
            FieldId = field.Id,
            Field = field
        };

        item.Change(value);

        return item;
    }

    public void Change(object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        switch (Field.Type, value)
        {
            case (CustomFieldType.Text, string text):
                Text = NormalizeText(text);
                break;
            case (CustomFieldType.Link, string link):
                Text = NormalizeLink(link);
                break;
            case (CustomFieldType.Number, decimal number):
                Number = NormalizeNumber(number);
                break;
            case (CustomFieldType.Date, DateOnly date):
                Date = date;
                break;
            case (CustomFieldType.Checkbox, true):
                Checked = true;
                break;
            case (CustomFieldType.List, CustomFieldOption option) when option.FieldId == FieldId:
                Option = option;
                OptionId = option.Id;
                break;
            case (CustomFieldType.Person, User user):
                User = user;
                UserId = user.Id;
                break;
            default:
                throw Invalid("no corresponde a su tipo");
        }
    }

    /// <summary>
    /// El valor como texto, para el historial. El número y la fecha no dependen del idioma, y una
    /// casilla marcada es "true".
    /// </summary>
    public string ToText()
    {
        return Field.Type switch
        {
            CustomFieldType.Number => Number!.Value.ToString(
                "0.####",
                CultureInfo.InvariantCulture),
            CustomFieldType.Date => Date!.Value.ToString("O", CultureInfo.InvariantCulture),
            CustomFieldType.List => Option!.Name,
            CustomFieldType.Checkbox => "true",
            CustomFieldType.Person => User!.FullName?.FullName ?? User.Email.Value,
            _ => Text!
        };
    }

    private string NormalizeText(string text)
    {
        var trimmed = text.Trim();

        if (trimmed.Length is 0 or > MaxTextLength || trimmed.Any(char.IsControl))
        {
            throw Invalid($"debe ser un texto de una línea, de hasta {MaxTextLength} caracteres");
        }

        return trimmed;
    }

    private string NormalizeLink(string link)
    {
        var trimmed = link.Trim();

        if (trimmed.Length > MaxLinkLength
            || trimmed.Any(char.IsControl)
            || !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw Invalid("debe ser un enlace completo, que empiece con http:// o https://");
        }

        return trimmed;
    }

    private decimal NormalizeNumber(decimal number)
    {
        if (Math.Abs(number) >= NumberLimit || decimal.Round(number, NumberDecimals) != number)
        {
            throw Invalid(
                $"debe ser un número de hasta 11 enteros y {NumberDecimals} decimales");
        }

        return number;
    }

    private ArgumentException Invalid(string reason)
    {
        return new ArgumentException($"El valor de \"{Field.Name}\" {reason}.");
    }
}
