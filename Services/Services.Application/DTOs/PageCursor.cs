using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;

namespace Services.Application.DTOs;

/// <summary>Posición de un elemento en una lista por fecha. Sigue siendo válida aunque el elemento se elimine.</summary>
public readonly record struct PageCursor(DateTimeOffset CreatedAt, Guid Id)
{
    public override string ToString()
    {
        return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{CreatedAt.UtcTicks}_{Id:N}")));
    }

    public static PageCursor Parse(string value)
    {
        try
        {
            var parts = Encoding.UTF8
                .GetString(Base64Url.DecodeFromChars(value))
                .Split('_');

            if (parts.Length == 2
                && long.TryParse(
                    parts[0],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var ticks)
                && ticks <= DateTimeOffset.MaxValue.UtcTicks
                && Guid.TryParseExact(parts[1], "N", out var id))
            {
                return new PageCursor(
                    new DateTimeOffset(ticks, TimeSpan.Zero),
                    id);
            }
        }
        catch (FormatException)
        {
            // Se responde igual que con cualquier otro cursor no válido.
        }

        throw new ValidationException("El cursor no es válido.");
    }
}
