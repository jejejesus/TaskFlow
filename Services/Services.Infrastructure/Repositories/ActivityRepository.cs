using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class ActivityRepository(AppDbContext dbContext) : IActivityRepository
{
    public async Task AddAsync(
        ActivityEvent activityEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(activityEvent);

        await dbContext.ActivityEvents.AddAsync(
            activityEvent,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<ActivityEvent> Items, int TotalCount)> GetPagedAsync(
        IReadOnlyCollection<Guid> teamIds,
        Guid? personalUserId,
        Guid? projectId,
        ActivityEventType? type,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var teamIdList = teamIds.ToList();
        var personalId = personalUserId ?? Guid.Empty;

        IQueryable<ActivityEvent> query = dbContext.ActivityEvents
            .AsNoTracking()
            .Include(activityEvent => activityEvent.Actor)
            .Include(activityEvent => activityEvent.Team)
            .Include(activityEvent => activityEvent.Project)
            .Where(activityEvent =>
                (activityEvent.TeamId != null
                    && teamIdList.Contains(activityEvent.TeamId.Value))
                || (activityEvent.TeamId == null
                    && activityEvent.ActorUserId == personalId));

        if (projectId.HasValue)
        {
            query = query.Where(
                activityEvent => activityEvent.ProjectId == projectId.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(
                activityEvent => activityEvent.Type == type.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(activityEvent => activityEvent.CreatedAt)
            .ThenByDescending(activityEvent => activityEvent.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
