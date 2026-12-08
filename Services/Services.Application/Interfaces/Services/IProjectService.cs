using Services.Application.DTOs.Projects;
using Services.Domain.Enums;

namespace Services.Application.Interfaces.Services;

public interface IProjectService
{
    Task<ProjectResponse> CreateAsync(
        Guid userId,
        CreateProjectRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectResponse>> GetAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectResponse>> GetByTeamIdAsync(
        Guid userId,
        Guid teamId,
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

    Task DeleteAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ProjectSummaryResponse> GetSummaryAsync(
    Guid userId,
    Guid projectId,
    CancellationToken cancellationToken = default);

    Task<ProjectResponse> ChangeStatusAsync(
        Guid userId,
        Guid projectId,
        ProjectStatus status,
        CancellationToken cancellationToken = default);

    Task<ProjectResponse> AssignLeadAsync(
        Guid userId,
        Guid projectId,
        Guid leadUserId,
        CancellationToken cancellationToken = default);

    Task<ProjectSettingsResponse> GetSettingsAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<ProjectSettingsResponse> UpdateSettingsAsync(
        Guid userId,
        Guid projectId,
        UpdateProjectSettingsRequest request,
        CancellationToken cancellationToken = default);
}