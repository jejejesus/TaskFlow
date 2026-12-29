using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

/// <summary>
/// Acceso de una persona a una tarea. El rol es null en las tareas personales, que solo ve su
/// dueño. <paramref name="ProjectStatus"/> es null en las tareas sin proyecto.
/// </summary>
public sealed record TaskAccess(
    Guid UserId,
    Guid TaskId,
    string Title,
    Guid? ProjectId,
    Guid? TeamId,
    TeamRole? Role,
    ProjectLifecycleStatus? ProjectStatus = null)
{
    public bool CanContribute => Role != TeamRole.Viewer
        && (ProjectStatus is null or ProjectLifecycleStatus.Active);

    /// <summary>Un Admin también puede eliminar lo que agregaron otras personas.</summary>
    public bool CanDelete(Guid authorId)
    {
        return CanContribute && (Role == TeamRole.Admin || authorId == UserId);
    }
}
