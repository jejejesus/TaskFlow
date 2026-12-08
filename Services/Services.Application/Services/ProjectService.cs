using Services.Application.DTOs.Activity;
using Services.Application.DTOs.Projects;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class ProjectService(
    IProjectRepository projectRepository,
    ITeamRepository? teamRepository = null,
    IActivityService? activityService = null,
    IAuditLogService? auditLogService = null
) : IProjectService
{
    public async Task<ProjectResponse> CreateAsync(
        Guid userId,
        CreateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUserId(userId);

        var name = ProjectName.Create(request.Name);

        if (!Enum.IsDefined(request.Template))
        {
            throw new ValidationException(
                "La plantilla del proyecto no es válida.");
        }

        await EnsureCanUseTeamAsync(
            request.TeamId,
            userId,
            cancellationToken);

        var key = await ResolveKeyAsync(
            request.Key,
            name.Value,
            cancellationToken);

        var leadUserId = request.LeadUserId ?? userId;

        await EnsureLeadIsAllowedAsync(
            request.TeamId,
            leadUserId,
            userId,
            cancellationToken);

        var project = Project.Create(
            userId: userId,
            name: name,
            description: request.Description,
            color: request.Color,
            teamId: request.TeamId,
            key: key,
            template: request.Template,
            leadUserId: leadUserId
        );

        await projectRepository.AddAsync(
            project,
            cancellationToken
        );

        await RecordActivityAsync(
            userId,
            ActivityEventType.ProjectCreated,
            $"Creó el proyecto '{project.Name.Value}'.",
            project.TeamId,
            project.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectCreated,
            "Project",
            $"Creó el proyecto '{project.Name.Value}'.",
            project.Id,
            project.TeamId,
            cancellationToken);

        return MapToResponse(project);
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var projects = await projectRepository.GetAllByUserIdAsync(
            userId,
            cancellationToken
        );

        return projects.Select(MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetByTeamIdAsync(
        Guid userId,
        Guid teamId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        if (teamId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del equipo no es válido."
            );
        }

        if (teamRepository is not null)
        {
            var membership = await teamRepository.GetMembershipAsync(
                teamId,
                userId,
                cancellationToken
            );

            if (membership is null)
            {
                throw new ForbiddenException(
                    "No perteneces al equipo indicado."
                );
            }
        }

        var projects = await projectRepository.GetByTeamIdAsync(
            teamId,
            cancellationToken
        );

        return projects.Select(MapToResponse).ToList();
    }

    public async Task<ProjectResponse> GetByIdAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        var project = await GetOwnedProjectAsync(
            userId,
            projectId,
            cancellationToken
        );

        return MapToResponse(project);
    }

    public async Task<ProjectResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        UpdateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, projectId);

        var project = await GetOwnedProjectAsync(
            userId,
            projectId,
            cancellationToken
        );

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        var name = ProjectName.Create(request.Name);

        project.UpdateDetails(
            name: name,
            description: request.Description,
            color: request.Color
        );

        await projectRepository.UpdateAsync(
            project,
            cancellationToken
        );

        await RecordActivityAsync(
            userId,
            ActivityEventType.ProjectUpdated,
            $"Actualizó el proyecto '{project.Name.Value}'.",
            project.TeamId,
            project.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectUpdated,
            "Project",
            $"Actualizó el proyecto '{project.Name.Value}'.",
            project.Id,
            project.TeamId,
            cancellationToken);

        return MapToResponse(project);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        var project = await GetOwnedProjectAsync(
            userId,
            projectId,
            cancellationToken
        );

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        if (await projectRepository.HasTasksAsync(
            projectId,
            cancellationToken))
        {
            throw new InvalidOperationException(
                "No se puede eliminar el proyecto porque tiene tareas asociadas."
            );
        }

        await RecordActivityAsync(
            userId,
            ActivityEventType.ProjectDeleted,
            $"Eliminó el proyecto '{project.Name.Value}'.",
            project.TeamId,
            project.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectDeleted,
            "Project",
            $"Eliminó el proyecto '{project.Name.Value}'.",
            project.Id,
            project.TeamId,
            cancellationToken);

        project.MarkDeleted();

        await projectRepository.UpdateAsync(
            project,
            cancellationToken
        );
    }

    private async Task<Project> GetOwnedProjectAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var project = await projectRepository.GetByIdAsync(
            projectId,
            userId,
            cancellationToken
        );

        return project ?? throw new KeyNotFoundException(
            "El proyecto no existe."
        );
    }

    private async Task<ProjectKey> ResolveKeyAsync(
        string? requestedKey,
        string projectName,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(requestedKey))
        {
            var key = ProjectKey.Create(requestedKey);

            if (await projectRepository.KeyExistsAsync(
                key.Value,
                cancellationToken))
            {
                throw new ValidationException(
                    $"La clave '{key.Value}' ya está en uso.");
            }

            return key;
        }

        var baseKey = ProjectKey.FromName(projectName).Value;
        var candidate = baseKey;
        var suffix = 1;

        while (await projectRepository.KeyExistsAsync(
            candidate,
            cancellationToken))
        {
            suffix++;

            if (suffix > 9999)
            {
                throw new ValidationException(
                    "No se pudo generar una clave única para el proyecto.");
            }

            var suffixValue = suffix.ToString();
            var baseLength = ProjectKey.MaxLength - suffixValue.Length;
            var prefix = baseKey[..Math.Min(baseKey.Length, baseLength)];
            candidate = $"{prefix}{suffixValue}";
        }

        return ProjectKey.Create(candidate);
    }

    private async Task EnsureLeadIsAllowedAsync(
        Guid? teamId,
        Guid leadUserId,
        Guid projectOwnerId,
        CancellationToken cancellationToken)
    {
        if (leadUserId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del responsable no es válido.");
        }

        if (!teamId.HasValue)
        {
            if (leadUserId != projectOwnerId)
            {
                throw new ForbiddenException(
                    "El responsable de un proyecto personal debe ser su propietario.");
            }

            return;
        }

        if (teamRepository is null)
        {
            return;
        }

        var membership = await teamRepository.GetMembershipAsync(
            teamId.Value,
            leadUserId,
            cancellationToken);

        if (membership is null)
        {
            throw new ValidationException(
                "El responsable debe pertenecer al equipo del proyecto.");
        }
    }

    private static string GetStatusLabel(ProjectStatus status)
    {
        return status switch
        {
            ProjectStatus.Active => "Activo",
            ProjectStatus.Archived => "Archivado",
            ProjectStatus.Closed => "Cerrado",
            ProjectStatus.Deleted => "Eliminado",
            _ => status.ToString()
        };
    }

    private async Task EnsureCanUseTeamAsync(
        Guid? teamId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (!teamId.HasValue)
        {
            return;
        }

        if (teamId.Value == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del equipo no es válido.");
        }

        if (teamRepository is null)
        {
            return;
        }

        var membership = await teamRepository.GetMembershipAsync(
            teamId.Value,
            userId,
            cancellationToken);

        if (membership is null)
        {
            throw new ForbiddenException(
                "No perteneces al equipo indicado.");
        }

        if (membership.Role == TeamRole.Viewer)
        {
            throw new ForbiddenException(
                "Los usuarios con rol de solo lectura no pueden crear proyectos en el equipo.");
        }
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
                "Los usuarios con rol de solo lectura no pueden modificar proyectos.");
        }
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido."
            );
        }
    }

    private static void ValidateIdentifiers(
        Guid userId,
        Guid projectId)
    {
        ValidateUserId(userId);

        if (projectId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del proyecto no es válido."
            );
        }
    }

    private async Task RecordActivityAsync(
        Guid userId,
        ActivityEventType type,
        string message,
        Guid? teamId,
        Guid? projectId,
        CancellationToken cancellationToken)
    {
        if (activityService is null)
        {
            return;
        }

        await activityService.RecordAsync(
            new ActivityEventRequest(
                ActorUserId: userId,
                Type: type,
                Message: message,
                TeamId: teamId,
                ProjectId: projectId),
            cancellationToken);
    }

    private async Task RecordAuditAsync(
        Guid userId,
        AuditAction action,
        string entityType,
        string description,
        Guid? entityId,
        Guid? teamId,
        CancellationToken cancellationToken)
    {
        if (auditLogService is null)
        {
            return;
        }

        await auditLogService.RecordAsync(
            userId,
            action,
            entityType,
            description,
            entityId,
            teamId,
            cancellationToken: cancellationToken);
    }

    private static ProjectResponse MapToResponse(Project project)
    {
        var settings = project.Settings
            ?? ProjectSettings.CreateForTemplate(project.Id, project.Template);

        return new ProjectResponse(
            Id: project.Id,
            Name: project.Name.Value,
            Description: project.Description,
            Color: project.Color,
            TeamId: project.TeamId,
            TeamName: project.Team?.Name.Value,
            Key: project.Key.Value,
            Status: project.Status,
            Template: project.Template,
            LeadUserId: project.LeadUserId,
            LeadName: project.LeadUser?.FullName?.FullName
                ?? project.LeadUser?.Email.Value,
            Settings: MapSettings(settings),
            CreatedAt: project.CreatedAt,
            UpdatedAt: project.UpdatedAt
        );
    }

    private static ProjectSettingsResponse MapSettings(
        ProjectSettings settings)
    {
        return new ProjectSettingsResponse(
            EnableBoard: settings.EnableBoard,
            EnableSprints: settings.EnableSprints,
            EnableComponents: settings.EnableComponents,
            EnableVersions: settings.EnableVersions);
    }

    public async Task<ProjectResponse> ChangeStatusAsync(
        Guid userId,
        Guid projectId,
        ProjectStatus status,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        if (!Enum.IsDefined(status) || status == ProjectStatus.Deleted)
        {
            throw new ValidationException(
                "El estado del proyecto no es válido.");
        }

        var project = await GetOwnedProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        project.ChangeStatus(status);

        await projectRepository.UpdateAsync(
            project,
            cancellationToken);

        var statusLabel = GetStatusLabel(status);

        await RecordActivityAsync(
            userId,
            ActivityEventType.ProjectUpdated,
            $"Cambió el estado del proyecto '{project.Name.Value}' a {statusLabel}.",
            project.TeamId,
            project.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectStatusChanged,
            "Project",
            $"Cambió el estado del proyecto '{project.Name.Value}' a {statusLabel}.",
            project.Id,
            project.TeamId,
            cancellationToken);

        return MapToResponse(project);
    }

    public async Task<ProjectResponse> AssignLeadAsync(
        Guid userId,
        Guid projectId,
        Guid leadUserId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        if (leadUserId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del responsable no es válido.");
        }

        var project = await GetOwnedProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        await EnsureLeadIsAllowedAsync(
            project.TeamId,
            leadUserId,
            project.UserId,
            cancellationToken);

        project.AssignLead(leadUserId);

        await projectRepository.UpdateAsync(
            project,
            cancellationToken);

        await RecordActivityAsync(
            userId,
            ActivityEventType.ProjectUpdated,
            $"Asignó un nuevo responsable al proyecto '{project.Name.Value}'.",
            project.TeamId,
            project.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectLeadAssigned,
            "Project",
            $"Asignó un nuevo responsable al proyecto '{project.Name.Value}'.",
            project.Id,
            project.TeamId,
            cancellationToken);

        var updatedProject = await GetOwnedProjectAsync(
            userId,
            projectId,
            cancellationToken);

        return MapToResponse(updatedProject);
    }

    public async Task<ProjectSettingsResponse> GetSettingsAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        var project = await GetOwnedProjectAsync(
            userId,
            projectId,
            cancellationToken);

        var settings = project.GetOrCreateSettings();

        return MapSettings(settings);
    }

    public async Task<ProjectSettingsResponse> UpdateSettingsAsync(
        Guid userId,
        Guid projectId,
        UpdateProjectSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, projectId);

        var project = await GetOwnedProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await EnsureCanManageProjectAsync(
            project,
            userId,
            cancellationToken);

        var settings = project.GetOrCreateSettings();

        settings.Update(
            request.EnableBoard,
            request.EnableSprints,
            request.EnableComponents,
            request.EnableVersions);

        await projectRepository.UpdateAsync(
            project,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectSettingsUpdated,
            "Project",
            $"Actualizó la configuración del proyecto '{project.Name.Value}'.",
            project.Id,
            project.TeamId,
            cancellationToken);

        return MapSettings(settings);
    }

    public async Task<ProjectSummaryResponse> GetSummaryAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException(
                "El identificador del usuario es obligatorio.",
                nameof(userId));

        if (projectId == Guid.Empty)
            throw new ArgumentException(
                "El identificador del proyecto es obligatorio.",
                nameof(projectId));

        var project = await projectRepository.GetByIdAsync(
            projectId,
            userId,
            cancellationToken);

        if (project is null)
            throw new KeyNotFoundException(
                "El proyecto no existe o no pertenece al usuario.");

        var taskCounts = await projectRepository.GetTaskCountsByProjectAsync(
            projectId,
            cancellationToken);

        var totalTasks = taskCounts.Values.Sum();

        var completedTasks = taskCounts.GetValueOrDefault(
            TaskCurrentStatus.Done,
            0);

        var pendingTasks = totalTasks - completedTasks;

        var progressPercentage = totalTasks == 0
            ? 0m
            : Math.Round(
                completedTasks * 100m / totalTasks,
                2);

        return new ProjectSummaryResponse(
            ProjectId: project.Id,
            ProjectName: project.Name.Value,
            TotalTasks: totalTasks,
            CompletedTasks: completedTasks,
            PendingTasks: pendingTasks,
            ProgressPercentage: progressPercentage);
    }

}