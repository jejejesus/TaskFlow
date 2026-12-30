using Services.Application.DTOs.Activity;
using Services.Application.DTOs.CustomFields;
using Services.Application.DTOs.Realtime;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Services.Application.Services;

public sealed class CustomFieldService(
    IProjectRepository projectRepository,
    ICustomFieldRepository fieldRepository,
    ITeamRepository teamRepository,
    IActivityService activityService,
    IAuditLogService auditLogService,
    IRealtimeNotifier realtimeNotifier,
    ITaskHistoryRepository historyRepository
) : ICustomFieldService
{
    public async Task<IReadOnlyList<CustomFieldResponse>> GetAllAsync(
        Guid userId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        await GetProjectAsync(userId, projectId, cancellationToken);

        var fields = await fieldRepository.GetByProjectIdAsync(projectId, cancellationToken);
        var counts = await fieldRepository.GetTaskCountsAsync(projectId, cancellationToken);

        return fields.Select(field => MapToResponse(field, counts)).ToList();
    }

    public async Task<CustomFieldResponse> CreateAsync(
        Guid userId,
        Guid projectId,
        CreateCustomFieldRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var project = await GetEditableProjectAsync(userId, projectId, cancellationToken);

        var response = await fieldRepository.RunExclusiveAsync(projectId, async () =>
        {
            var fields = await fieldRepository.GetByProjectIdAsync(projectId, cancellationToken);

            if (fields.Count >= CustomField.MaxPerProject)
            {
                throw new InvalidOperationException(
                    $"Un proyecto puede tener hasta {CustomField.MaxPerProject} campos personalizados.");
            }

            EnsureNameIsAvailable(fields, request.Name);

            var field = CustomField.Create(
                projectId,
                request.Name,
                request.Type,
                request.IsRequired,
                position: fields.Count,
                request.Options);

            await fieldRepository.AddAsync(field, cancellationToken);

            await RecordAsync(
                userId,
                project,
                $"Creó el campo '{field.Name}' en el proyecto '{project.Name.Value}'.",
                cancellationToken);

            return MapToResponse(field, new Dictionary<Guid, int>());
        }, cancellationToken);

        await NotifyChangedAsync(userId, project);

        return response;
    }

    public async Task<CustomFieldResponse> UpdateAsync(
        Guid userId,
        Guid projectId,
        Guid fieldId,
        UpdateCustomFieldRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var project = await GetEditableProjectAsync(userId, projectId, cancellationToken);

        var response = await fieldRepository.RunExclusiveAsync(projectId, async () =>
        {
            var fields = (await fieldRepository.GetByProjectIdAsync(
                projectId,
                cancellationToken)).ToList();
            var field = FindField(fields, fieldId);

            EnsureNameIsAvailable(fields.Where(item => item.Id != fieldId), request.Name);

            if (request.Position is int position)
            {
                if (position < 0 || position >= fields.Count)
                {
                    throw new ValidationException("La posición del campo no es válida.");
                }

                fields.Remove(field);
                fields.Insert(position, field);
            }

            field.UpdateDetails(request.Name, request.IsRequired);
            Renumber(fields);

            if (request.Options is not null)
            {
                var removedIds = field
                    .SetOptions(request.Options
                        .Select(option => (option.Id, option.Name))
                        .ToList())
                    .Select(option => option.Id)
                    .ToList();

                if (removedIds.Count > 0)
                {
                    await RecordLostValuesAsync(
                        userId,
                        project,
                        fieldId,
                        value => removedIds.Contains(value.OptionId!.Value),
                        cancellationToken);
                }
            }

            await fieldRepository.SaveChangesAsync(cancellationToken);

            await RecordAsync(
                userId,
                project,
                $"Actualizó el campo '{field.Name}' del proyecto '{project.Name.Value}'.",
                cancellationToken);

            var counts = await fieldRepository.GetTaskCountsAsync(projectId, cancellationToken);

            return MapToResponse(field, counts);
        }, cancellationToken);

        await NotifyChangedAsync(userId, project);

        return response;
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid projectId,
        Guid fieldId,
        CancellationToken cancellationToken = default)
    {
        var project = await GetEditableProjectAsync(userId, projectId, cancellationToken);

        await fieldRepository.RunExclusiveAsync(projectId, async () =>
        {
            var fields = (await fieldRepository.GetByProjectIdAsync(
                projectId,
                cancellationToken)).ToList();
            var field = FindField(fields, fieldId);

            await RecordLostValuesAsync(
                userId,
                project,
                fieldId,
                _ => true,
                cancellationToken);

            await fieldRepository.DeleteAsync(field, cancellationToken);

            fields.Remove(field);
            Renumber(fields);
            await fieldRepository.SaveChangesAsync(cancellationToken);

            await RecordAsync(
                userId,
                project,
                $"Eliminó el campo '{field.Name}' del proyecto '{project.Name.Value}'.",
                cancellationToken);

            return true;
        }, cancellationToken);

        await NotifyChangedAsync(userId, project);
    }

    /// <summary>Guarda en el historial de cada tarea el valor que está por perder.</summary>
    private async Task RecordLostValuesAsync(
        Guid userId,
        Project project,
        Guid fieldId,
        Func<CustomFieldValue, bool> isLost,
        CancellationToken cancellationToken)
    {
        var values = await fieldRepository.GetValuesByFieldIdAsync(fieldId, cancellationToken);

        await historyRepository.AddAsync(
            values
                .Where(isLost)
                .Select(value => TaskHistoryEntry.Create(
                    value.TaskId,
                    userId,
                    project.TeamId,
                    project.TeamId,
                    [TaskFieldChange.ForCustomField(value.Field, value.ToText(), newValue: null)]))
                .ToList(),
            cancellationToken);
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
    /// En un equipo, los campos los configuran los administradores, igual que los estatus; en un
    /// proyecto personal, su dueño, que es el único que puede obtenerlo.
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

            if (membership?.Role != TeamRole.Admin)
            {
                throw new ForbiddenException(
                    "Solo un administrador del equipo puede configurar los campos personalizados.");
            }
        }

        ProjectAccess.EnsureIsActive(project.Status);

        return project;
    }

    private static CustomField FindField(IEnumerable<CustomField> fields, Guid fieldId)
    {
        return fields.FirstOrDefault(field => field.Id == fieldId)
            ?? throw new KeyNotFoundException("El campo no existe.");
    }

    private static void Renumber(List<CustomField> fields)
    {
        for (var index = 0; index < fields.Count; index++)
        {
            fields[index].MoveTo(index);
        }
    }

    private static void EnsureNameIsAvailable(IEnumerable<CustomField> fields, string name)
    {
        var normalizedName = CustomField.NormalizeName(name);

        if (fields.Any(field => field.NormalizedName == normalizedName))
        {
            throw new InvalidOperationException(
                "Ya existe un campo con ese nombre en el proyecto.");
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

    private static CustomFieldResponse MapToResponse(
        CustomField field,
        IReadOnlyDictionary<Guid, int> counts)
    {
        return new CustomFieldResponse(
            Id: field.Id,
            Name: field.Name,
            Type: field.Type,
            IsRequired: field.IsRequired,
            Position: field.Position,
            TaskCount: counts.GetValueOrDefault(field.Id),
            Options: field.Options
                .OrderBy(option => option.Position)
                .Select(option => new CustomFieldOptionResponse(
                    option.Id,
                    option.Name,
                    counts.GetValueOrDefault(option.Id)))
                .ToList());
    }
}
