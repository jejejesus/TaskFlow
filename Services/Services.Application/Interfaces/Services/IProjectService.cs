using Services.Application.DTOs.Projects;
using Services.Domain.Enums;

namespace Services.Application.Interfaces.Services;

public interface IProjectService
{
    Task<ProjectResponse> CreateAsync(
        Guid userId,
        CreateProjectRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Clave libre para un proyecto con ese nombre. Sin equipo, es personal.</summary>
    Task<ProjectKeySuggestionResponse> SuggestKeyAsync(
        Guid userId,
        string? name,
        Guid? teamId,
        CancellationToken cancellationToken = default);

    /// <summary>Sin estado, los devuelve todos.</summary>
    Task<IReadOnlyList<ProjectResponse>> GetAllAsync(
        Guid userId,
        ProjectLifecycleStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectResponse>> GetByTeamIdAsync(
        Guid userId,
        Guid teamId,
        ProjectLifecycleStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<ProjectResponse> GetByIdAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ProjectResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Archiva, cierra o reactiva el proyecto.</summary>
    Task<ProjectResponse> ChangeStatusAsync(
        Guid userId,
        Guid projectId,
        ChangeProjectStatusRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina un proyecto sin tareas. Si tiene en la papelera, solo lo hace con includeTrash, y
    /// también las elimina definitivamente.
    /// </summary>
    Task DeleteAsync(
        Guid userId,
        Guid projectId,
        bool includeTrash = false,
        CancellationToken cancellationToken = default);

    Task<ProjectSummaryResponse> GetSummaryAsync(
    Guid userId,
    Guid projectId,
    CancellationToken cancellationToken = default);
}