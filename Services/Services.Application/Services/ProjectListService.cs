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

public sealed class ProjectListService(
    IProjectRepository projectRepository,
    IProjectListRepository listRepository,
    ITeamRepository teamRepository,
    IActivityService activityService,
    IAuditLogService auditLogService,
    IRealtimeNotifier realtimeNotifier,
    ITaskHistoryRepository historyRepository
) : IProjectListService
{
    public async Task<IReadOnlyList<ProjectListResponse>> GetAllAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await GetProjectAsync(userId, projectId, cancellationToken);

        var lists = await listRepository.GetByProjectIdAsync(
            projectId,
            cancellationToken);
        var counts = await listRepository.GetTaskCountsAsync(
            projectId,
            cancellationToken);

        return lists
            .Select(list => MapToResponse(
                list,
                counts.GetValueOrDefault(list.Id)))
            .ToList();
    }

    public async Task<ProjectListResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateProjectListRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var project = await GetEditableProjectAsync(
            userId,
            projectId,
            cancellationToken);

        var response = await listRepository.RunExclusiveAsync(projectId, async () =>
        {
            var lists = await listRepository.GetByProjectIdAsync(
                projectId,
                cancellationToken);

            if (lists.Count >= ProjectList.MaxPerProject)
            {
                throw new InvalidOperationException(
                    $"Un proyecto puede tener hasta {ProjectList.MaxPerProject} listas.");
            }

            EnsureNameIsAvailable(lists, request.Name);

            var list = ProjectList.Create(
                projectId,
                request.Name,
                position: lists.Count);

            await listRepository.AddAsync(list, cancellationToken);

            await RecordAsync(
                userId,
                project,
                $"Creó la lista '{list.Name}' en el proyecto '{project.Name.Value}'.",
                cancellationToken);

            return MapToResponse(list, taskCount: 0);
        }, cancellationToken);

        await NotifyChangedAsync(userId, project);

        return response;
    }

    public async Task<ProjectListResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid listId,
        UpdateProjectListRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var project = await GetEditableProjectAsync(
            userId,
            projectId,
            cancellationToken);

        var response = await listRepository.RunExclusiveAsync(projectId, async () =>
        {
            var lists = (await listRepository.GetByProjectIdAsync(
                projectId,
                cancellationToken)).ToList();
            var list = FindList(lists, listId);

            EnsureNameIsAvailable(
                lists.Where(item => item.Id != listId),
                request.Name);

            if (request.Position is int position)
            {
                if (position < 0 || position >= lists.Count)
                {
                    throw new ValidationException(
                        "La posición de la lista no es válida.");
                }

                lists.Remove(list);
                lists.Insert(position, list);
            }

            list.Rename(request.Name);
            Renumber(lists);

            await listRepository.SaveChangesAsync(cancellationToken);

            await RecordAsync(
                userId,
                project,
                $"Actualizó la lista '{list.Name}' del proyecto '{project.Name.Value}'.",
                cancellationToken);

            var counts = await listRepository.GetTaskCountsAsync(
                projectId,
                cancellationToken);

            return MapToResponse(list, counts.GetValueOrDefault(list.Id));
        }, cancellationToken);

        await NotifyChangedAsync(userId, project);

        return response;
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid listId,
        CancellationToken cancellationToken = default)
    {
        var project = await GetEditableProjectAsync(
            userId,
            projectId,
            cancellationToken);

        await listRepository.RunExclusiveAsync(projectId, async () =>
        {
            var lists = (await listRepository.GetByProjectIdAsync(
                projectId,
                cancellationToken)).ToList();
            var list = FindList(lists, listId);

            await historyRepository.AddAsync(
                TaskHistoryEntry.CreateForAll(
                    await listRepository.GetTaskIdsAsync(listId, cancellationToken),
                    userId,
                    project.TeamId,
                    TaskField.List,
                    list.Name,
                    newValue: null),
                cancellationToken);

            await listRepository.DeleteAsync(list, cancellationToken);

            lists.Remove(list);
            Renumber(lists);
            await listRepository.SaveChangesAsync(cancellationToken);

            await RecordAsync(
                userId,
                project,
                $"Eliminó la lista '{list.Name}' del proyecto '{project.Name.Value}'.",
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
    /// En un equipo, las listas las cambian administradores y miembros; en un proyecto personal,
    /// su dueño, que es el único que puede obtenerlo.
    /// </summary>
    private async Task<Project> GetEditableProjectAsync(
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

            if (membership is null || membership.Role == TeamRole.Viewer)
            {
                throw new ForbiddenException(
                    "Los usuarios con rol de solo lectura no pueden modificar las listas.");
            }
        }

        ProjectAccess.EnsureIsActive(project.Status);

        return project;
    }

    private static ProjectList FindList(
        IEnumerable<ProjectList> lists,
        Guid listId)
    {
        return lists.FirstOrDefault(list => list.Id == listId)
            ?? throw new KeyNotFoundException("La lista no existe.");
    }

    private static void Renumber(List<ProjectList> lists)
    {
        for (var index = 0; index < lists.Count; index++)
        {
            lists[index].MoveTo(index);
        }
    }

    private static void EnsureNameIsAvailable(
        IEnumerable<ProjectList> lists,
        string name)
    {
        var normalizedName = ProjectList.NormalizeName(name);

        if (lists.Any(list => list.NormalizedName == normalizedName))
        {
            throw new InvalidOperationException(
                "Ya existe una lista con ese nombre en el proyecto.");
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

    private static ProjectListResponse MapToResponse(
        ProjectList list,
        int taskCount)
    {
        return new ProjectListResponse(
            Id: list.Id,
            Name: list.Name,
            Position: list.Position,
            TaskCount: taskCount);
    }
}
