using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeTaskFollowerRepository(FakeTeamRepository teamRepository) : ITaskFollowerRepository
{
    public List<TaskFollower> Followers { get; } = new();

    /// <summary>Quienes siguen hoy la tarea.</summary>
    public IEnumerable<Guid> Following(Guid taskId)
        => Followers.Where(item => item.TaskId == taskId && item.IsFollowing).Select(item => item.UserId);

    public Task<IReadOnlyList<TaskFollower>> GetFollowingAsync(Guid taskId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskFollower>>(Followers
            .Where(item => item.TaskId == taskId && item.IsFollowing)
            .ToList());

    public Task<IReadOnlyList<TaskFollower>> GetByTaskIdsAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TaskFollower>>(Followers.Where(item => taskIds.Contains(item.TaskId)).ToList());

    public Task<IReadOnlySet<Guid>> LockMembersAsync(Guid teamId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlySet<Guid>>(teamRepository.Memberships
            .Where(item => item.TeamId == teamId && userIds.Contains(item.UserId))
            .Select(item => item.UserId)
            .ToHashSet());

    public Task SaveAsync(IReadOnlyCollection<TaskFollower> added, IReadOnlyCollection<TaskFollower> removed, CancellationToken cancellationToken = default)
    {
        Followers.AddRange(added);
        Followers.RemoveAll(removed.Contains);
        return Task.CompletedTask;
    }
}
