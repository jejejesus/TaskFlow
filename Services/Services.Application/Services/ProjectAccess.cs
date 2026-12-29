using Services.Application.Exceptions;
using Services.Domain.Enums;

namespace Services.Application.Services;

internal static class ProjectAccess
{
    /// <summary>
    /// Un proyecto archivado o cerrado es de solo lectura, igual que sus tareas. Una tarea sin
    /// proyecto no tiene estado.
    /// </summary>
    public static void EnsureIsActive(ProjectLifecycleStatus? status)
    {
        if (status is ProjectLifecycleStatus.Archived or ProjectLifecycleStatus.Closed)
        {
            var name = status == ProjectLifecycleStatus.Archived ? "archivado" : "cerrado";

            throw new ForbiddenException(
                $"El proyecto está {name} y es de solo lectura.");
        }
    }
}
