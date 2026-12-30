using Services.Application.DTOs.Activity;
using Services.Application.DTOs.Projects;
using Services.Application.DTOs.Realtime;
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
    IAuditLogService? auditLogService = null,
    IRealtimeNotifier? realtimeNotifier = null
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

        await EnsureCanUseTeamAsync(
            request.TeamId,
            userId,
            cancellationToken);

        var requestedKey = CreateKey(request.Key);
        var spaceId = request.TeamId ?? userId;

        var project = await projectRepository.RunExclusiveInSpaceAsync(
            spaceId,
            async () =>
            {
                var keys = await projectRepository.GetKeysAsync(spaceId, cancellationToken);

                if (requestedKey is not null)
                {
                    EnsureKeyIsAvailable(keys, requestedKey, projectId: null);
                }

                var newProject = Project.Create(
                    userId: userId,
                    name: name,
                    description: request.Description,
                    color: request.Color,
                    teamId: request.TeamId,
                    key: requestedKey ?? ProjectKey.Suggest(name.Value, keys.Keys.ToHashSet())
                );

                await projectRepository.AddAsync(newProject, cancellationToken);

                return newProject;
            },
            cancellationToken);

        await NotifyChangedAsync(userId, project);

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

    public async Task<ProjectKeySuggestionResponse> SuggestKeyAsync(
        Guid userId,
        string? name,
        Guid? teamId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        await EnsureCanUseTeamAsync(teamId, userId, cancellationToken);

        var keys = await projectRepository.GetKeysAsync(teamId ?? userId, cancellationToken);
        var key = ProjectKey.Suggest(name ?? string.Empty, keys.Keys.ToHashSet());

        return new ProjectKeySuggestionResponse(key.Value);
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetAllAsync(
        Guid userId,
        ProjectLifecycleStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ValidateStatus(status);

        var projects = await projectRepository.GetAllByUserIdAsync(
            userId,
            cancellationToken
        );

        return FilterByStatus(projects, status).Select(MapToResponse).ToList();
    }

    public async Task<IReadOnlyList<ProjectResponse>> GetByTeamIdAsync(
        Guid userId,
        Guid teamId,
        ProjectLifecycleStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        ValidateStatus(status);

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

        return FilterByStatus(projects, status).Select(MapToResponse).ToList();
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

        ProjectAccess.EnsureIsActive(project.Status);

        var name = ProjectName.Create(request.Name);

        project.UpdateDetails(
            name: name,
            description: request.Description,
            color: request.Color
        );

        var key = CreateKey(request.Key);

        if (key is null || key == project.Key)
        {
            await projectRepository.UpdateAsync(project, cancellationToken);
        }
        else
        {
            await projectRepository.RunExclusiveInSpaceAsync(
                project.SpaceId,
                async () =>
                {
                    var keys = await projectRepository.GetKeysAsync(
                        project.SpaceId,
                        cancellationToken);

                    EnsureKeyIsAvailable(keys, key, project.Id);
                    project.ChangeKey(key);

                    await projectRepository.UpdateAsync(project, cancellationToken);

                    return project;
                },
                cancellationToken);
        }

        await NotifyChangedAsync(userId, project);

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

    public async Task<ProjectResponse> ChangeStatusAsync(
        Guid userId,
        Guid projectId,
        ChangeProjectStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateIdentifiers(userId, projectId);
        ValidateStatus(request.Status);

        var (project, changed) = await projectRepository.RunExclusiveAsync(
            projectId,
            async () =>
            {
                var project = await GetOwnedProjectAsync(userId, projectId, cancellationToken);

                await EnsureCanManageProjectAsync(project, userId, cancellationToken);

                var changed = project.ChangeStatus(request.Status);

                if (changed)
                {
                    await projectRepository.UpdateAsync(project, cancellationToken);
                }

                return (project, changed);
            },
            cancellationToken);

        if (!changed)
        {
            return MapToResponse(project);
        }

        await NotifyChangedAsync(userId, project);

        var verb = project.Status switch
        {
            ProjectLifecycleStatus.Archived => "Archivó",
            ProjectLifecycleStatus.Closed => "Cerró",
            _ => "Reactivó"
        };
        var message = $"{verb} el proyecto '{project.Name.Value}'.";

        await RecordActivityAsync(
            userId,
            ActivityEventType.ProjectStatusChanged,
            message,
            project.TeamId,
            project.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectStatusChanged,
            "Project",
            message,
            project.Id,
            project.TeamId,
            cancellationToken);

        return MapToResponse(project);
    }

    private static void ValidateStatus(ProjectLifecycleStatus? status)
    {
        if (status is ProjectLifecycleStatus value && !Enum.IsDefined(value))
        {
            throw new ValidationException("El estado del proyecto no es válido.");
        }
    }

    private static IEnumerable<Project> FilterByStatus(
        IEnumerable<Project> projects,
        ProjectLifecycleStatus? status)
    {
        return projects.Where(project => status is null || project.Status == status);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid projectId,
        bool includeTrash = false,
        CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(userId, projectId);

        // Mientras tanto, nadie crea, elimina ni restaura tareas del proyecto.
        var project = await projectRepository.RunExclusiveAsync(
            projectId,
            () => DeleteLockedAsync(userId, projectId, includeTrash, cancellationToken),
            cancellationToken);

        await NotifyChangedAsync(userId, project);
    }

    private async Task<Project> DeleteLockedAsync(
        Guid userId,
        Guid projectId,
        bool includeTrash,
        CancellationToken cancellationToken)
    {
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

        var tasksInTrash = await projectRepository.CountTasksInTrashAsync(
            projectId,
            cancellationToken);

        if (tasksInTrash > 0)
        {
            if (!includeTrash)
            {
                throw new InvalidOperationException(tasksInTrash == 1
                    ? "El proyecto tiene una tarea en la papelera. Confirma que también se elimine definitivamente."
                    : $"El proyecto tiene {tasksInTrash} tareas en la papelera. Confirma que también se eliminen definitivamente.");
            }

            await projectRepository.DeleteTasksInTrashAsync(projectId, cancellationToken);
        }

        var message = tasksInTrash switch
        {
            0 => $"Eliminó el proyecto '{project.Name.Value}'.",
            1 => $"Eliminó el proyecto '{project.Name.Value}' y su tarea de la papelera.",
            _ => $"Eliminó el proyecto '{project.Name.Value}' y sus {tasksInTrash} tareas de la papelera."
        };

        await RecordActivityAsync(
            userId,
            ActivityEventType.ProjectDeleted,
            message,
            project.TeamId,
            project.Id,
            cancellationToken);

        await RecordAuditAsync(
            userId,
            AuditAction.ProjectDeleted,
            "Project",
            message,
            project.Id,
            project.TeamId,
            cancellationToken);

        await projectRepository.DeleteAsync(
            project,
            cancellationToken
        );

        return project;
    }

    private Task NotifyChangedAsync(Guid userId, Project project)
    {
        return realtimeNotifier?.NotifyAsync(
                userId,
                project.TeamId,
                new RealtimeEvent(RealtimeEventType.Project, ProjectId: project.Id))
            ?? Task.CompletedTask;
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

    private static ProjectKey? CreateKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        try
        {
            return ProjectKey.Create(key);
        }
        catch (ArgumentException)
        {
            throw new ValidationException(
                $"La clave debe tener de 2 a {ProjectKey.MaxLength} letras de la A a la Z o números, y empezar con letra.");
        }
    }

    /// <summary>Un proyecto sí puede volver a usar una de sus claves anteriores.</summary>
    private static void EnsureKeyIsAvailable(
        IReadOnlyDictionary<string, Guid> keys,
        ProjectKey key,
        Guid? projectId)
    {
        if (keys.TryGetValue(key.Value, out var ownerId) && ownerId != projectId)
        {
            throw new ValidationException(
                $"La clave {key.Value} ya la usa, o la usó antes, otro proyecto de este espacio. Elige otra.");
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
        return new ProjectResponse(
            Id: project.Id,
            Name: project.Name.Value,
            Key: project.Key.Value,
            Description: project.Description,
            Color: project.Color,
            Status: project.Status,
            TeamId: project.TeamId,
            TeamName: project.Team?.Name.Value,
            CreatedAt: project.CreatedAt,
            UpdatedAt: project.UpdatedAt
        );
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