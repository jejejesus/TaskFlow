using Services.Application.DTOs.Activity;
using Services.Application.DTOs.Projects;
using Services.Application.DTOs.Realtime;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class ProjectStatusService(
    IProjectRepository projectRepository,
    IProjectStatusRepository statusRepository,
    ITeamRepository teamRepository,
    IActivityService activityService,
    IAuditLogService auditLogService,
    IRealtimeNotifier realtimeNotifier,
    ITaskHistoryRepository historyRepository
) : IProjectStatusService
{
    public async Task<IReadOnlyList<ProjectStatusResponse>> GetAllAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await GetProjectAsync(userId, projectId, cancellationToken);

        var statuses = await statusRepository.GetByProjectIdAsync(
            projectId,
            cancellationToken);
        var counts = await statusRepository.GetTaskCountsAsync(
            projectId,
            cancellationToken);

        return statuses
            .Select(status => MapToResponse(
                status,
                counts.GetValueOrDefault(status.Id)))
            .ToList();
    }

    public async Task<ProjectStatusResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateProjectStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var project = await GetConfigurableProjectAsync(
            userId,
            projectId,
            cancellationToken);

        var response = await statusRepository.RunExclusiveAsync(projectId, async () =>
        {
            var statuses = await statusRepository.GetByProjectIdAsync(
                projectId,
                cancellationToken);

            if (statuses.Count >= ProjectStatus.MaxPerProject)
            {
                throw new InvalidOperationException(
                    $"Un proyecto puede tener hasta {ProjectStatus.MaxPerProject} estatus.");
            }

            EnsureNameIsAvailable(statuses, request.Name);

            var status = ProjectStatus.Create(
                projectId,
                request.Name,
                request.Color,
                request.Group,
                statuses.Count(item => item.Group == request.Group));

            await statusRepository.AddAsync(status, cancellationToken);

            await RecordAsync(
                userId,
                project,
                $"Creó el estatus '{status.Name}' en el proyecto '{project.Name.Value}'.",
                cancellationToken);

            return MapToResponse(status, taskCount: 0);
        }, cancellationToken);

        await NotifyChangedAsync(userId, project);

        return response;
    }

    public async Task<ProjectStatusResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid statusId,
        UpdateProjectStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var project = await GetConfigurableProjectAsync(
            userId,
            projectId,
            cancellationToken);

        var response = await statusRepository.RunExclusiveAsync(projectId, async () =>
        {
            var statuses = await statusRepository.GetByProjectIdAsync(
                projectId,
                cancellationToken);
            var status = FindStatus(statuses, statusId);

            EnsureNameIsAvailable(
                statuses.Where(item => item.Id != statusId),
                request.Name);

            var group = GetGroup(statuses, status.Group);

            if (request.Position is int position)
            {
                if (position < 0 || position >= group.Count)
                {
                    throw new ValidationException(
                        "La posición del estatus no es válida.");
                }

                group.Remove(status);
                group.Insert(position, status);
            }

            status.UpdateDetails(request.Name, request.Color);
            Renumber(group);

            await statusRepository.SaveChangesAsync(cancellationToken);

            await RecordAsync(
                userId,
                project,
                $"Actualizó el estatus '{status.Name}' del proyecto '{project.Name.Value}'.",
                cancellationToken);

            var counts = await statusRepository.GetTaskCountsAsync(
                projectId,
                cancellationToken);

            return MapToResponse(status, counts.GetValueOrDefault(status.Id));
        }, cancellationToken);

        await NotifyChangedAsync(userId, project);

        return response;
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid statusId,
        Guid? moveTo,
        CancellationToken cancellationToken = default)
    {
        var project = await GetConfigurableProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await statusRepository.RunExclusiveAsync(projectId, async () =>
        {
            var statuses = await statusRepository.GetByProjectIdAsync(
                projectId,
                cancellationToken);
            var status = FindStatus(statuses, statusId);
            var remaining = GetGroup(statuses, status.Group);
            remaining.Remove(status);

            if (remaining.Count == 0
                && status.Group != TaskCurrentStatus.InProgress)
            {
                throw new InvalidOperationException(
                    "El proyecto debe conservar al menos un estatus pendiente y uno terminado.");
            }

            var target = moveTo is null
                ? null
                : statuses.FirstOrDefault(item => item.Id == moveTo
                        && item.Id != statusId)
                    ?? throw new ValidationException(
                        "El estatus que recibirá las tareas no es válido.");

            if (target is null)
            {
                var counts = await statusRepository.GetTaskCountsAsync(
                    projectId,
                    cancellationToken);

                if (counts.GetValueOrDefault(statusId) > 0)
                {
                    throw new InvalidOperationException(
                        "El estatus tiene tareas. Elige a cuál pasarlas.");
                }
            }

            var taskIds = await statusRepository.GetTaskIdsAsync(statusId, cancellationToken);

            // Sin destino, solo quedan tareas en la papelera. Pasan al primero de su grupo o, si
            // queda vacío, al primero pendiente, sin pedirle a nadie que lo elija.
            var receiver = target
                ?? (taskIds.Count == 0
                    ? null
                    : remaining.FirstOrDefault()
                        ?? GetGroup(statuses, TaskCurrentStatus.Todo)[0]);

            if (receiver is not null)
            {
                await historyRepository.AddAsync(
                    TaskHistoryEntry.CreateForAll(
                        taskIds,
                        userId,
                        project.TeamId,
                        TaskField.Status,
                        status.Name,
                        receiver.Name),
                    cancellationToken);
            }

            await statusRepository.DeleteAsync(
                status,
                receiver,
                cancellationToken);

            Renumber(remaining);
            await statusRepository.SaveChangesAsync(cancellationToken);

            await RecordAsync(
                userId,
                project,
                target is null
                    ? $"Eliminó el estatus '{status.Name}' del proyecto '{project.Name.Value}'."
                    : $"Eliminó el estatus '{status.Name}' del proyecto '{project.Name.Value}' y pasó sus tareas a '{target.Name}'.",
                cancellationToken);

            return true;
        }, cancellationToken);

        await NotifyChangedAsync(userId, project);
    }

    private async Task<Project> GetProjectAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty || projectId == Guid.Empty)
        {
            throw new ValidationException("El identificador no es válido.");
        }

        return await projectRepository.GetByIdAsync(
                projectId,
                userId,
                cancellationToken)
            ?? throw new KeyNotFoundException("El proyecto no existe.");
    }

    /// <summary>
    /// En un equipo solo configura el administrador; en un proyecto personal, su dueño, que es
    /// el único que puede obtenerlo.
    /// </summary>
    private async Task<Project> GetConfigurableProjectAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var project = await GetProjectAsync(userId, projectId, cancellationToken);

        if (project.TeamId is Guid teamId)
        {
            var membership = await teamRepository.GetMembershipAsync(
                teamId,
                userId,
                cancellationToken);

            if (membership?.Role != TeamRole.Admin)
            {
                throw new ForbiddenException(
                    "Solo un administrador del equipo puede configurar los estatus.");
            }
        }

        ProjectAccess.EnsureIsActive(project.Status);

        return project;
    }

    private static ProjectStatus FindStatus(
        IEnumerable<ProjectStatus> statuses,
        Guid statusId)
    {
        return statuses.FirstOrDefault(status => status.Id == statusId)
            ?? throw new KeyNotFoundException("El estatus no existe.");
    }

    private static List<ProjectStatus> GetGroup(
        IEnumerable<ProjectStatus> statuses,
        TaskCurrentStatus group)
    {
        return statuses
            .Where(status => status.Group == group)
            .OrderBy(status => status.Position)
            .ToList();
    }

    private static void Renumber(List<ProjectStatus> group)
    {
        for (var index = 0; index < group.Count; index++)
        {
            group[index].MoveTo(index);
        }
    }

    private static void EnsureNameIsAvailable(
        IEnumerable<ProjectStatus> statuses,
        string name)
    {
        var normalizedName = ProjectStatus.NormalizeName(name);

        if (statuses.Any(status => status.NormalizedName == normalizedName))
        {
            throw new InvalidOperationException(
                "Ya existe un estatus con ese nombre en el proyecto.");
        }
    }

    private Task NotifyChangedAsync(Guid userId, Project project)
    {
        return realtimeNotifier.NotifyAsync(
            userId,
            project.TeamId,
            new RealtimeEvent(RealtimeEventType.Project, ProjectId: project.Id));
    }

    private async Task RecordAsync(
        Guid userId,
        Project project,
        string message,
        CancellationToken cancellationToken)
    {
        await activityService.RecordAsync(
            new ActivityEventRequest(
                ActorUserId: userId,
                Type: ActivityEventType.ProjectUpdated,
                Message: message,
                TeamId: project.TeamId,
                ProjectId: project.Id),
            cancellationToken);

        await auditLogService.RecordAsync(
            userId,
            AuditAction.ProjectUpdated,
            "Project",
            message,
            project.Id,
            project.TeamId,
            cancellationToken: cancellationToken);
    }

    private static ProjectStatusResponse MapToResponse(
        ProjectStatus status,
        int taskCount)
    {
        return new ProjectStatusResponse(
            Id: status.Id,
            Name: status.Name,
            Color: status.Color,
            Group: status.Group,
            Position: status.Position,
            TaskCount: taskCount);
    }
}
