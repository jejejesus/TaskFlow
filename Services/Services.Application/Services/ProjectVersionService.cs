using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class ProjectVersionService(
    IProjectVersionRepository versionRepository,
    IProjectRepository projectRepository,
    ITeamRepository? teamRepository = null,
    IAuditLogService? auditLogService = null
) : IProjectVersionService
{
    public async Task<IReadOnlyList<ProjectVersionResponse>> GetByProjectAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        var versions = await versionRepository.GetByProjectIdAsync(
            projectId,
            cancellationToken);

        return versions.Select(MapToResponse).ToList();
    }

    public async Task<ProjectVersionResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateProjectVersionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, projectId);

        var project = await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        if (await versionRepository.NameExistsAsync(
            projectId,
            request.Name,
            cancellationToken: cancellationToken))
        {
            throw new ValidationException(
                "Ya existe una versión con ese nombre en el proyecto.");
        }

        var version = ProjectVersion.Create(
            projectId,
            request.Name,
            request.Description,
            request.ReleaseDate);

        await versionRepository.AddAsync(
            version,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectVersionCreated,
            $"Creó la versión '{version.Name}'.",
            version.Id,
            project,
            cancellationToken);

        return MapToResponse(version);
    }

    public async Task<ProjectVersionResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid versionId,
        UpdateProjectVersionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, projectId);
        ValidateVersionId(versionId);

        var project = await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        var version = await GetVersionAsync(
            versionId,
            projectId,
            cancellationToken);

        if (await versionRepository.NameExistsAsync(
            projectId,
            request.Name,
            versionId,
            cancellationToken))
        {
            throw new ValidationException(
                "Ya existe una versión con ese nombre en el proyecto.");
        }

        version.UpdateDetails(
            request.Name,
            request.Description,
            request.ReleaseDate);

        await versionRepository.UpdateAsync(
            version,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectVersionUpdated,
            $"Actualizó la versión '{version.Name}'.",
            version.Id,
            project,
            cancellationToken);

        return MapToResponse(version);
    }

    public async Task<ProjectVersionResponse> ReleaseAsync(
        Guid userId,
        Guid projectId,
        Guid versionId,
        DateTimeOffset? releaseDate,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);
        ValidateVersionId(versionId);

        var project = await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        var version = await GetVersionAsync(
            versionId,
            projectId,
            cancellationToken);

        version.Release(releaseDate);

        await versionRepository.UpdateAsync(
            version,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectVersionReleased,
            $"Publicó la versión '{version.Name}'.",
            version.Id,
            project,
            cancellationToken);

        return MapToResponse(version);
    }

    public async Task<ProjectVersionResponse> ArchiveAsync(
        Guid userId,
        Guid projectId,
        Guid versionId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);
        ValidateVersionId(versionId);

        var project = await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        var version = await GetVersionAsync(
            versionId,
            projectId,
            cancellationToken);

        version.Archive();

        await versionRepository.UpdateAsync(
            version,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectVersionArchived,
            $"Archivó la versión '{version.Name}'.",
            version.Id,
            project,
            cancellationToken);

        return MapToResponse(version);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid versionId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);
        ValidateVersionId(versionId);

        var project = await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        var version = await GetVersionAsync(
            versionId,
            projectId,
            cancellationToken);

        await versionRepository.DeleteAsync(
            version,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectVersionDeleted,
            $"Eliminó la versión '{version.Name}'.",
            version.Id,
            project,
            cancellationToken);
    }

    private async Task<Project> GetAccessibleProjectAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        return await projectRepository.GetByIdAsync(
            projectId,
            userId,
            cancellationToken)
            ?? throw new KeyNotFoundException(
                "El proyecto no existe.");
    }

    private async Task<ProjectVersion> GetVersionAsync(
        Guid versionId,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        return await versionRepository.GetByIdAsync(
            versionId,
            projectId,
            cancellationToken)
            ?? throw new KeyNotFoundException(
                "La versión no existe.");
    }

    private async Task EnsureCanManageProjectAsync(
        Project project,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (!project.TeamId.HasValue)
        {
            if (project.UserId != userId)
            {
                throw new ForbiddenException(
                    "No puedes modificar este proyecto.");
            }

            return;
        }

        if (teamRepository is null)
        {
            return;
        }

        var membership = await teamRepository.GetMembershipAsync(
            project.TeamId.Value,
            userId,
            cancellationToken);

        if (membership is null)
        {
            throw new ForbiddenException(
                "No perteneces al equipo de este proyecto.");
        }

        if (membership.Role == TeamRole.Viewer)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden modificar versiones.");
        }
    }

    private async Task RecordAuditAsync(
        Guid userId,
        AuditAction action,
        string description,
        Guid versionId,
        Project project,
        CancellationToken cancellationToken)
    {
        if (auditLogService is null)
        {
            return;
        }

        await auditLogService.RecordAsync(
            userId,
            action,
            "ProjectVersion",
            description,
            versionId,
            project.TeamId,
            cancellationToken: cancellationToken);
    }

    private static void ValidateIdentifiers(
        Guid userId,
        Guid projectId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido.");
        }

        if (projectId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del proyecto no es válido.");
        }
    }

    private static void ValidateVersionId(Guid versionId)
    {
        if (versionId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador de la versión no es válido.");
        }
    }

    private static ProjectVersionResponse MapToResponse(
        ProjectVersion version)
    {
        return new ProjectVersionResponse(
            Id: version.Id,
            ProjectId: version.ProjectId,
            Name: version.Name,
            Description: version.Description,
            ReleaseDate: version.ReleaseDate,
            Status: version.Status,
            CreatedAt: version.CreatedAt,
            UpdatedAt: version.UpdatedAt);
    }
}
