namespace Services.Domain.Entities;

/// <summary>Comentario de una tarea. El texto es Markdown y se guarda como se escribió.</summary>
public sealed class TaskComment
{
    public const int MaxBodyLength = 5000;

    public Guid Id { get; private set; }

    public Guid TaskId { get; private set; }

    public Guid AuthorId { get; private set; }

    public User? Author { get; private set; }

    public string Body { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Es null si el texto nunca cambió.</summary>
    public DateTimeOffset? EditedAt { get; private set; }

    public ICollection<CommentReaction> Reactions { get; private set; } =
        new List<CommentReaction>();

    private TaskComment()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public static TaskComment Create(
        Guid taskId,
        Guid authorId,
        string? body,
        DateTimeOffset? utcNow = null)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador de la tarea es obligatorio.",
                nameof(taskId));
        }

        if (authorId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del autor es obligatorio.",
                nameof(authorId));
        }

        return new TaskComment
        {
            Id = Guid.NewGuid(),
            TaskId = taskId,
            AuthorId = authorId,
            Body = NormalizeBody(body),
            CreatedAt = utcNow ?? DateTimeOffset.UtcNow
        };
    }

    /// <summary>Devuelve false si el texto es el mismo.</summary>
    public bool Edit(string? body, DateTimeOffset? utcNow = null)
    {
        var normalized = NormalizeBody(body);

        if (Body == normalized)
        {
            return false;
        }

        Body = normalized;
        EditedAt = utcNow ?? DateTimeOffset.UtcNow;

        return true;
    }

    /// <summary>Devuelve false si la persona ya había reaccionado con ese emoji.</summary>
    public bool AddReaction(Guid userId, string? emoji)
    {
        var reaction = new CommentReaction(Id, userId, emoji);

        if (FindReaction(userId, reaction.Emoji) is not null)
        {
            return false;
        }

        Reactions.Add(reaction);

        return true;
    }

    /// <summary>Devuelve false si la persona no había reaccionado con ese emoji.</summary>
    public bool RemoveReaction(Guid userId, string? emoji)
    {
        CommentReaction.EnsureIsAllowed(emoji);

        return FindReaction(userId, emoji) is CommentReaction reaction
            && Reactions.Remove(reaction);
    }

    private CommentReaction? FindReaction(Guid userId, string? emoji)
    {
        return Reactions.FirstOrDefault(
            reaction => reaction.UserId == userId && reaction.Emoji == emoji);
    }

    private static string NormalizeBody(string? body)
    {
        // PostgreSQL no acepta el carácter nulo.
        var normalized = (body ?? string.Empty).Replace("\0", string.Empty).Trim();

        if (normalized.Length == 0)
        {
            throw new ArgumentException("El comentario no puede estar vacío.");
        }

        if (normalized.Length > MaxBodyLength)
        {
            throw new ArgumentException(
                $"El comentario no puede superar los {MaxBodyLength} caracteres.");
        }

        return normalized;
    }
}
