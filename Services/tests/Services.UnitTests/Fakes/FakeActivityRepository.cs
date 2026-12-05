using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.UnitTests.Fakes;

public sealed class FakeActivityRepository : IActivityRepository
{
    public List<ActivityEvent> Events { get; } = new();

    public Task AddAsync(
        ActivityEvent activityEvent,
        CancellationToken cancellationToken = default)
    {
        Events.Add(activityEvent);
        return Task.CompletedTask;
    }

    public Task<(IReadOnlyList<ActivityEvent> Items, int TotalCount)> GetPagedAsync(
        IReadOnlyCollection<Guid> teamIds,
        Guid? personalUserId,
        Guid? projectId,
        ActivityEventType? type,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var teamIdSet = teamIds.ToHashSet();
        var personalId = personalUserId ?? Guid.Empty;

        var query = Events
            .Where(activityEvent =>
                (activityEvent.TeamId.HasValue
                    && teamIdSet.Contains(activityEvent.TeamId.Value))
                || (!activityEvent.TeamId.HasValue
                    && activityEvent.ActorUserId == personalId));

        if (projectId.HasValue)
        {
            query = query.Where(
                activityEvent => activityEvent.ProjectId == projectId.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(activityEvent => activityEvent.Type == type.Value);
        }

        var ordered = query
            .OrderByDescending(activityEvent => activityEvent.CreatedAt)
            .ThenByDescending(activityEvent => activityEvent.Id)
            .ToList();

        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult<(IReadOnlyList<ActivityEvent>, int)>(
            (items, ordered.Count));
    }
}
