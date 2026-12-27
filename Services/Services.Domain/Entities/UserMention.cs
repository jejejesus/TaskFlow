namespace Services.Domain.Entities;

public sealed class UserMention
{
    public Guid Id { get; private set; }

    public Guid TaskId { get; private set; }

    /// <summary>Es null si la mención está en el título o la descripción de la tarea.</summary>
    public Guid? CommentId { get; private set; }

    public Guid? TeamId { get; private set; }

    public Guid MentionedUserId { get; private set; }

    public Guid MentionedByUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public TaskItem? Task { get; private set; }

    public Team? Team { get; private set; }

    public User? MentionedUser { get; private set; }

    public User? MentionedBy { get; private set; }

    private UserMention()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private UserMention(
        Guid taskId,
        Guid? commentId,
        Guid? teamId,
        Guid mentionedUserId,
        Guid mentionedByUserId,
        DateTimeOffset utcNow)
    {
        if (taskId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador de la tarea es obligatorio.",
                nameof(taskId));
        }

        if (mentionedUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del usuario mencionado es obligatorio.",
                nameof(mentionedUserId));
        }

        if (mentionedByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del autor de la mención es obligatorio.",
                nameof(mentionedByUserId));
        }

        if (mentionedUserId == mentionedByUserId)
        {
            throw new ArgumentException(
                "Un usuario no puede mencionarse a sí mismo.",
                nameof(mentionedUserId));
        }

        Id = Guid.NewGuid();
        TaskId = taskId;
        CommentId = commentId;
        TeamId = teamId == Guid.Empty ? null : teamId;
        MentionedUserId = mentionedUserId;
        MentionedByUserId = mentionedByUserId;
        CreatedAt = utcNow;
    }

    public static UserMention Create(
        Guid taskId,
        Guid mentionedUserId,
        Guid mentionedByUserId,
        Guid? teamId = null,
        DateTimeOffset? utcNow = null,
        Guid? commentId = null)
    {
        return new UserMention(
            taskId,
            commentId,
            teamId,
            mentionedUserId,
            mentionedByUserId,
            utcNow ?? DateTimeOffset.UtcNow);
    }
}
