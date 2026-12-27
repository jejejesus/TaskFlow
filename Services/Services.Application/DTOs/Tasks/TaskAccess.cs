using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

/// <summary>
/// Acceso de una persona a una tarea. El rol es null en las tareas personales, que solo ve su
/// dueño.
/// </summary>
public sealed record TaskAccess(
    Guid UserId,
    Guid TaskId,
    string Title,
    Guid? ProjectId,
    Guid? TeamId,
    TeamRole? Role)
{
    public bool CanContribute => Role != TeamRole.Viewer;

    /// <summary>Un Admin también puede eliminar lo que agregaron otras personas.</summary>
    public bool CanDelete(Guid authorId)
    {
        return Role == TeamRole.Admin || (CanContribute && authorId == UserId);
    }
}
