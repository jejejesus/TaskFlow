namespace Services.Domain.Entities;

/// <summary>Emoji con el que una persona reaccionó a un comentario.</summary>
public sealed class CommentReaction
{
    public const int MaxEmojiLength = 16;

    /// <summary>Emojis disponibles, en el orden en que se muestran.</summary>
    public static readonly IReadOnlyList<string> AllowedEmojis =
        ["👍", "👎", "❤️", "🎉", "😄", "😮", "😢", "👀"];

    public Guid CommentId { get; private set; }

    public Guid UserId { get; private set; }

    public string Emoji { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    private CommentReaction()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    internal CommentReaction(Guid commentId, Guid userId, string? emoji)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador de la persona es obligatorio.",
                nameof(userId));
        }

        EnsureIsAllowed(emoji);

        CommentId = commentId;
        UserId = userId;
        Emoji = emoji!;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    internal static void EnsureIsAllowed(string? emoji)
    {
        if (emoji is null || !AllowedEmojis.Contains(emoji))
        {
            throw new ArgumentException("El emoji indicado no está disponible.");
        }
    }
}
