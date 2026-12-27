using Services.Application.DTOs.Notifications;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;

namespace Services.UnitTests.Fakes;

public sealed class FakeNotificationRepository : INotificationRepository
{
    public List<Notification> Notifications { get; } = new();

    public List<PendingEmail> Emails { get; } = new();

    public List<NotificationPreference> Preferences { get; } = new();

    public Task AddAsync(
        Notification notification,
        PendingEmail? email,
        CancellationToken cancellationToken = default)
    {
        Notifications.Add(notification);

        if (email is not null)
        {
            Emails.Add(email);
        }

        return Task.CompletedTask;
    }

    public Task AddRangeAsync(
        IReadOnlyCollection<Notification> notifications,
        IReadOnlyCollection<PendingEmail> emails,
        CancellationToken cancellationToken = default)
    {
        Notifications.AddRange(notifications);
        Emails.AddRange(emails);
        return Task.CompletedTask;
    }

    public Task<(IReadOnlyList<Notification> Items, int TotalCount)>
        GetPagedByUserIdAsync(
            Guid userId,
            NotificationQuery query,
            CancellationToken cancellationToken = default)
    {
        var itemsQuery = Notifications.Where(
            notification => notification.UserId == userId);

        if (query.IsRead.HasValue)
        {
            itemsQuery = itemsQuery.Where(
                notification => notification.IsRead == query.IsRead.Value);
        }

        if (query.Type.HasValue)
        {
            itemsQuery = itemsQuery.Where(
                notification => notification.Type == query.Type.Value);
        }

        var ordered = itemsQuery
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.Id)
            .ToList();

        var items = ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return Task.FromResult<(IReadOnlyList<Notification>, int)>(
            (items, ordered.Count));
    }

    public Task<int> CountUnreadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Notifications.Count(
            notification => notification.UserId == userId
                && !notification.IsRead));

    public Task<Notification?> GetByIdAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Notifications.FirstOrDefault(
            notification => notification.Id == notificationId
                && notification.UserId == userId));

    public Task UpdateAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        Notifications.Remove(notification);
        return Task.CompletedTask;
    }

    public Task<int> MarkAllAsReadAsync(
        Guid userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        var unread = Notifications
            .Where(notification => notification.UserId == userId
                && !notification.IsRead)
            .ToList();

        foreach (var notification in unread)
        {
            notification.MarkAsRead(utcNow);
        }

        return Task.FromResult(unread.Count);
    }

    public Task<NotificationPreference?> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
        => Task.FromResult(Preferences.FirstOrDefault(
            preferences => preferences.UserId == userId));

    public Task<IReadOnlyList<NotificationPreference>> GetPreferencesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<NotificationPreference>>(Preferences
            .Where(preferences => userIds.Contains(preferences.UserId))
            .ToList());

    public Task AddPreferencesAsync(
        NotificationPreference preferences,
        CancellationToken cancellationToken = default)
    {
        Preferences.Add(preferences);
        return Task.CompletedTask;
    }

    public Task UpdatePreferencesAsync(
        NotificationPreference preferences,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
