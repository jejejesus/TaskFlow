namespace Services.Domain.Entities;

/// <summary>Imagen subida a TaskFlow que aparece en el texto de un comentario.</summary>
public sealed class CommentImage
{
    public Guid CommentId { get; private set; }

    public Guid FileId { get; private set; }

    private CommentImage()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    internal CommentImage(Guid commentId, Guid fileId)
    {
        CommentId = commentId;
        FileId = fileId;
    }
}
