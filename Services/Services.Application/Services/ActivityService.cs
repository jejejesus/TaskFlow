using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs;
using Services.Application.DTOs.Activity;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Services;

public sealed class ActivityService(
    IActivityRepository activityRepository,
    ITeamRepository teamRepository
) : IActivityService
{
    public async Task RecordAsync(
        ActivityEventRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var activityEvent = ActivityEvent.Create(
            actorUserId: request.ActorUserId,
            type: request.Type,
            message: request.Message,
            teamId: request.TeamId,
            projectId: request.ProjectId,
            taskId: request.TaskId,
            metadata: request.Metadata);

        await activityRepository.AddAsync(activityEvent, cancellationToken);
    }

    public async Task<PagedResponse<ActivityEventResponse>> GetFeedAsync(
        Guid userId,
        ActivityFeedQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidateUserId(userId);

        var normalizedQuery = ValidateAndNormalizeQuery(query);

        IReadOnlyCollection<Guid> teamIds;
        Guid? personalUserId = null;

        if (normalizedQuery.TeamId.HasValue)
        {
            var team = await teamRepository.GetByIdAsync(
                normalizedQuery.TeamId.Value,
                cancellationToken);

            if (team is null || !team.Memberships.Any(
                    membership => membership.UserId == userId))
            {
                throw new NotFoundException("El equipo no existe.");
            }

            teamIds = new[] { team.Id };
        }
        else
        {
            var teams = await teamRepository.GetAllByUserIdAsync(
                userId,
                cancellationToken);

            teamIds = teams.Select(team => team.Id).ToList();
            personalUserId = userId;
        }

        var (items, totalCount) = await activityRepository.GetPagedAsync(
            teamIds,
            personalUserId,
            normalizedQuery.ProjectId,
            normalizedQuery.Type,
            normalizedQuery.Page,
            normalizedQuery.PageSize,
            cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)normalizedQuery.PageSize);

        return new PagedResponse<ActivityEventResponse>(
            Items: items.Select(MapToResponse).ToList(),
            Page: normalizedQuery.Page,
            PageSize: normalizedQuery.PageSize,
            TotalCount: totalCount,
            TotalPages: totalPages);
    }

    private static ActivityFeedQuery ValidateAndNormalizeQuery(
        ActivityFeedQuery query)
    {
        if (query.Page < 1)
        {
            throw new ValidationException(
                "La página debe ser mayor o igual a 1.");
        }

        if (query.PageSize < 1 || query.PageSize > 100)
        {
            throw new ValidationException(
                "El tamaño de página debe estar entre 1 y 100.");
        }

        if (query.TeamId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del equipo no es válido.");
        }

        if (query.ProjectId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del proyecto no es válido.");
        }

        if (query.Type.HasValue && !Enum.IsDefined(query.Type.Value))
        {
            throw new ValidationException(
                "El tipo de evento de actividad no es válido.");
        }

        return query;
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del usuario no es válido.");
        }
    }

    private static ActivityEventResponse MapToResponse(ActivityEvent activityEvent)
    {
        var actor = activityEvent.Actor;

        return new ActivityEventResponse(
            Id: activityEvent.Id,
            Type: activityEvent.Type,
            Message: activityEvent.Message,
            ActorUserId: activityEvent.ActorUserId,
            ActorName: actor?.FullName?.FullName ?? actor?.Email.Value,
            TeamId: activityEvent.TeamId,
            TeamName: activityEvent.Team?.Name.Value,
            ProjectId: activityEvent.ProjectId,
            ProjectName: activityEvent.Project?.Name.Value,
            ProjectColor: activityEvent.Project?.Color,
            TaskId: activityEvent.TaskId,
            Metadata: activityEvent.Metadata,
            CreatedAt: activityEvent.CreatedAt);
    }
}
