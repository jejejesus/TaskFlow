using Services.Application.DTOs.Followers;
using Services.Application.DTOs.Realtime;
using Services.Application.DTOs.Tasks;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;

namespace Services.Application.Services;

public sealed class TaskFollowerService(
    ITaskFollowerRepository followerRepository,
    ITaskRepository taskRepository,
    IRealtimeNotifier realtimeNotifier
) : ITaskFollowerService
{
    public async Task<TaskFollowersResponse> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        await GetAccessAsync(userId, taskId, cancellationToken);

        return await GetResponseAsync(userId, taskId, cancellationToken);
    }

    public async Task<TaskFollowersResponse> SetFollowingAsync(
        Guid userId,
        Guid taskId,
        bool isFollowing,
        CancellationToken cancellationToken = default)
    {
        var (response, access) = await taskRepository.RunExclusiveAsync(
            [taskId],
            async () =>
            {
                var access = await GetAccessAsync(userId, taskId, cancellationToken);

                if (access.TeamId is Guid teamId)
                {
                    var members = await followerRepository.LockMembersAsync(
                        teamId,
                        [userId],
                        cancellationToken);

                    // Salió del equipo después de comprobar su acceso.
                    if (!members.Contains(userId))
                    {
                        throw TaskNotFound();
                    }
                }

                var current = await followerRepository.GetByTaskIdsAsync(
                    [taskId],
                    cancellationToken);
                var follower = current.FirstOrDefault(item => item.UserId == userId);
                List<TaskFollower> added = [];

                if (follower is null)
                {
                    follower = TaskFollower.Create(taskId, userId);
                    added.Add(follower);
                }

                follower.SetFollowing(isFollowing);

                await followerRepository.SaveAsync(added, removed: [], cancellationToken);

                return (
                    await GetResponseAsync(userId, taskId, cancellationToken),
                    access);
            },
            cancellationToken);

        await realtimeNotifier.NotifyAsync(
            userId,
            access.TeamId,
            new RealtimeEvent(
                RealtimeEventType.Followers,
                taskId,
                ProjectId: access.ProjectId));

        return response;
    }

    public async Task<bool> AddAsync(
        Guid? teamId,
        IReadOnlyCollection<NewFollower> followers,
        CancellationToken cancellationToken = default)
    {
        if (followers.Count == 0)
        {
            return false;
        }

        var allowed = followers.Select(item => item.UserId).ToHashSet();

        if (teamId is Guid id)
        {
            allowed.IntersectWith(await followerRepository.LockMembersAsync(
                id,
                allowed,
                cancellationToken));
        }

        var current = (await followerRepository.GetByTaskIdsAsync(
                followers.Select(item => item.TaskId).ToHashSet(),
                cancellationToken))
            .ToDictionary(item => (item.TaskId, item.UserId));
        var added = new List<TaskFollower>();
        var hasNew = false;

        foreach (var item in followers.Where(item => allowed.Contains(item.UserId)))
        {
            if (!current.TryGetValue((item.TaskId, item.UserId), out var follower))
            {
                follower = TaskFollower.Create(item.TaskId, item.UserId);
                current.Add((item.TaskId, item.UserId), follower);
                added.Add(follower);
            }

            var wasFollowing = follower.IsFollowing;
            follower.Apply(item.Reason);
            hasNew |= follower.IsFollowing && !wasFollowing;
        }

        await followerRepository.SaveAsync(added, removed: [], cancellationToken);

        return hasNew;
    }

    public async Task RemoveWithoutAccessAsync(
        IReadOnlyCollection<Guid> taskIds,
        Guid? teamId,
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        var current = await followerRepository.GetByTaskIdsAsync(taskIds, cancellationToken);

        if (current.Count == 0)
        {
            return;
        }

        IReadOnlySet<Guid> allowed = teamId is Guid id
            ? await followerRepository.LockMembersAsync(
                id,
                current.Select(item => item.UserId).ToHashSet(),
                cancellationToken)
            : new HashSet<Guid> { ownerId };

        await followerRepository.SaveAsync(
            added: [],
            removed: current.Where(item => !allowed.Contains(item.UserId)).ToList(),
            cancellationToken);
    }

    private async Task<TaskAccess> GetAccessAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        return await taskRepository.GetAccessAsync(taskId, userId, cancellationToken)
            ?? throw TaskNotFound();
    }

    private static NotFoundException TaskNotFound()
    {
        return new NotFoundException("La tarea no existe.");
    }

    private async Task<TaskFollowersResponse> GetResponseAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var followers = await followerRepository.GetFollowingAsync(
            taskId,
            cancellationToken);

        return new TaskFollowersResponse(
            IsFollowing: followers.Any(follower => follower.UserId == userId),
            Followers: followers
                .Select(follower => new TaskFollowerResponse(
                    UserId: follower.UserId,
                    Name: follower.User?.FullName?.FullName
                        ?? follower.User?.Email.Value
                        ?? "Usuario",
                    ProfilePhotoUrl: follower.User?.ProfilePhotoUrl?.Value))
                .OrderBy(follower => follower.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList());
    }
}
