using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.Application.Interfaces.Repositories;

public interface IActivityRepository
{
    Task AddAsync(
        ActivityEvent activityEvent,
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<ActivityEvent> Items, int TotalCount)> GetPagedAsync(
        IReadOnlyCollection<Guid> teamIds,
        Guid? personalUserId,
        Guid? projectId,
        ActivityEventType? type,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
