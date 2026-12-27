using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;

namespace Services.Application.DTOs.Comments;

/// <summary>Posición de un comentario. Sigue siendo válida aunque el comentario se elimine.</summary>
public readonly record struct CommentCursor(DateTimeOffset CreatedAt, Guid Id)
{
    public override string ToString()
    {
        return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{CreatedAt.UtcTicks}_{Id:N}")));
    }

    public static CommentCursor Parse(string value)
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
                return new CommentCursor(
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
