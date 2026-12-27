using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class TaskFollowerRepository(
    AppDbContext dbContext
) : ITaskFollowerRepository
{
    public async Task<IReadOnlyList<TaskFollower>> GetFollowingAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskFollowers
            .AsNoTracking()
            .Include(follower => follower.User)
            .Where(follower => follower.TaskId == taskId && follower.IsFollowing)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskFollower>> GetByTaskIdsAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TaskFollowers
            .Where(follower => taskIds.Contains(follower.TaskId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> LockMembersAsync(
        Guid teamId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var ids = userIds.ToArray();

        var memberships = await dbContext.TeamMemberships
            .FromSql(
                $"""
                SELECT * FROM "TeamMemberships"
                WHERE "TeamId" = {teamId} AND "UserId" = ANY ({ids})
                ORDER BY "Id"
                FOR SHARE
                """)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return memberships
            .Select(membership => membership.UserId)
            .ToHashSet();
    }

    public async Task SaveAsync(
        IReadOnlyCollection<TaskFollower> added,
        IReadOnlyCollection<TaskFollower> removed,
        CancellationToken cancellationToken = default)
    {
        dbContext.TaskFollowers.AddRange(added);
        dbContext.TaskFollowers.RemoveRange(removed);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
