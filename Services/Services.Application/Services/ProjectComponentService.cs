using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class ProjectComponentService(
    IProjectComponentRepository componentRepository,
    IProjectRepository projectRepository,
    ITeamRepository? teamRepository = null,
    IAuditLogService? auditLogService = null
) : IProjectComponentService
{
    public async Task<IReadOnlyList<ProjectComponentResponse>> GetByProjectAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        var components = await componentRepository.GetByProjectIdAsync(
            projectId,
            cancellationToken);

        return components.Select(MapToResponse).ToList();
    }

    public async Task<ProjectComponentResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateProjectComponentRequest request,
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

        if (await componentRepository.NameExistsAsync(
            projectId,
            request.Name,
            cancellationToken: cancellationToken))
        {
            throw new ValidationException(
                "Ya existe un componente con ese nombre en el proyecto.");
        }

        await EnsureLeadIsAllowedAsync(
            project,
            request.LeadUserId,
            cancellationToken);

        var component = ProjectComponent.Create(
            projectId,
            request.Name,
            request.Description,
            request.LeadUserId);

        await componentRepository.AddAsync(
            component,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectComponentCreated,
            $"Creó el componente '{component.Name}'.",
            component.Id,
            project,
            cancellationToken);

        return MapToResponse(component);
    }

    public async Task<ProjectComponentResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid componentId,
        UpdateProjectComponentRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, projectId);

        if (componentId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del componente no es válido.");
        }

        var project = await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        var component = await componentRepository.GetByIdAsync(
            componentId,
            projectId,
            cancellationToken)
            ?? throw new KeyNotFoundException(
                "El componente no existe.");

        if (await componentRepository.NameExistsAsync(
            projectId,
            request.Name,
            componentId,
            cancellationToken))
        {
            throw new ValidationException(
                "Ya existe un componente con ese nombre en el proyecto.");
        }

        await EnsureLeadIsAllowedAsync(
            project,
            request.LeadUserId,
            cancellationToken);

        component.UpdateDetails(
            request.Name,
            request.Description,
            request.LeadUserId);

        await componentRepository.UpdateAsync(
            component,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectComponentUpdated,
            $"Actualizó el componente '{component.Name}'.",
            component.Id,
            project,
            cancellationToken);

        return MapToResponse(component);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid componentId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        if (componentId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del componente no es válido.");
        }

        var project = await GetAccessibleProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        var component = await componentRepository.GetByIdAsync(
            componentId,
            projectId,
            cancellationToken)
            ?? throw new KeyNotFoundException(
                "El componente no existe.");

        await componentRepository.DeleteAsync(
            component,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectComponentDeleted,
            $"Eliminó el componente '{component.Name}'.",
            component.Id,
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
                "Los usuarios con rol de solo lectura no pueden modificar componentes.");
        }
    }

    private async Task EnsureLeadIsAllowedAsync(
        Project project,
        Guid? leadUserId,
        CancellationToken cancellationToken)
    {
        if (!leadUserId.HasValue)
        {
            return;
        }

        if (leadUserId.Value == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del responsable no es válido.");
        }

        if (!project.TeamId.HasValue)
        {
            if (leadUserId.Value != project.UserId)
            {
                throw new ValidationException(
                    "El responsable de un proyecto personal debe ser su propietario.");
            }

            return;
        }

        if (teamRepository is null)
        {
            return;
        }

        var membership = await teamRepository.GetMembershipAsync(
            project.TeamId.Value,
            leadUserId.Value,
            cancellationToken);

        if (membership is null)
        {
            throw new ValidationException(
                "El responsable debe pertenecer al equipo del proyecto.");
        }
    }

    private async Task RecordAuditAsync(
        Guid userId,
        AuditAction action,
        string description,
        Guid componentId,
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
            "ProjectComponent",
            description,
            componentId,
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

    private static ProjectComponentResponse MapToResponse(
        ProjectComponent component)
    {
        return new ProjectComponentResponse(
            Id: component.Id,
            ProjectId: component.ProjectId,
            Name: component.Name,
            Description: component.Description,
            LeadUserId: component.LeadUserId,
            LeadName: component.LeadUser?.FullName?.FullName
                ?? component.LeadUser?.Email.Value,
            CreatedAt: component.CreatedAt,
            UpdatedAt: component.UpdatedAt);
    }
}
