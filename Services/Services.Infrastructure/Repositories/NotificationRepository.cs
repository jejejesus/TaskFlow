using Microsoft.EntityFrameworkCore;
using Npgsql;
using Services.Application.DTOs.Notifications;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class NotificationRepository(
    AppDbContext dbContext
) : INotificationRepository
{
    public Task AddAsync(
        Notification notification,
        PendingEmail? email,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);

        return AddRangeAsync(
            [notification],
            email is null ? [] : [email],
            cancellationToken);
    }

    public async Task AddRangeAsync(
        IReadOnlyCollection<Notification> notifications,
        IReadOnlyCollection<PendingEmail> emails,
        CancellationToken cancellationToken = default)
    {
        dbContext.Notifications.AddRange(notifications);
        dbContext.PendingEmails.AddRange(emails);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.ForeignKeyViolation,
                ConstraintName: "FK_Notifications_Tasks_TaskId"
            })
        {
            // Alguien eliminó la tarea antes de que se enviara el aviso.
            throw new KeyNotFoundException("La tarea no existe.", exception);
        }
    }

    public async Task<(IReadOnlyList<Notification> Items, int TotalCount)>
        GetPagedByUserIdAsync(
            Guid userId,
            NotificationQuery query,
            CancellationToken cancellationToken = default)
    {
        IQueryable<Notification> notifications = dbContext.Notifications
            .AsNoTracking()
            .Include(notification => notification.Actor)
            .Where(notification => notification.UserId == userId);

        if (query.IsRead.HasValue)
        {
            notifications = notifications.Where(
                notification => notification.IsRead == query.IsRead.Value);
        }

        if (query.Type.HasValue)
        {
            notifications = notifications.Where(
                notification => notification.Type == query.Type.Value);
        }

        var totalCount = await notifications.CountAsync(cancellationToken);

        var items = await notifications
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<int> CountUnreadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Notifications
            .CountAsync(
                notification => notification.UserId == userId
                    && !notification.IsRead,
                cancellationToken);
    }

    public async Task<Notification?> GetByIdAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Notifications
            .Include(notification => notification.Actor)
            .FirstOrDefaultAsync(
                notification => notification.Id == notificationId
                    && notification.UserId == userId,
                cancellationToken);
    }

    public async Task UpdateAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        Notification notification,
        CancellationToken cancellationToken = default)
    {
        dbContext.Notifications.Remove(notification);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> MarkAllAsReadAsync(
        Guid userId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Notifications
            .Where(notification => notification.UserId == userId
                && !notification.IsRead)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(notification => notification.IsRead, true)
                    .SetProperty(notification => notification.ReadAt, utcNow),
                cancellationToken);
    }

    public async Task<NotificationPreference?> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.NotificationPreferences
            .FirstOrDefaultAsync(
                preferences => preferences.UserId == userId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationPreference>> GetPreferencesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.NotificationPreferences
            .AsNoTracking()
            .Where(preferences => userIds.Contains(preferences.UserId))
            .ToListAsync(cancellationToken);
    }

    public async Task AddPreferencesAsync(
        NotificationPreference preferences,
        CancellationToken cancellationToken = default)
    {
        await dbContext.NotificationPreferences.AddAsync(
            preferences,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdatePreferencesAsync(
        NotificationPreference preferences,
        CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
