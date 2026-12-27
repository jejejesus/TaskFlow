using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Realtime;
using Services.Application.DTOs.Notifications;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class NotificationServiceTests
{
    private readonly FakeNotificationRepository _notificationRepository = new();
    private readonly FakeUserRepository _userRepository = new();
    private readonly FakeEmailQueue _emailQueue = new();
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly NotificationService _sut;

    private readonly Guid _recipientId;
    private readonly Guid _actorId;

    public NotificationServiceTests()
    {
        _sut = new NotificationService(
            _notificationRepository,
            _userRepository,
            _emailQueue,
            _realtime);

        _recipientId = AddUser("recipient@example.com", "Receptora").Id;
        _actorId = AddUser("actor@example.com", "Actor").Id;
    }

    private User AddUser(string email, string name)
    {
        var user = User.Create(
            Email.Create(email),
            "hash",
            UserFullName.Create(name, "Apellido"));

        _userRepository.Users.Add(user);

        return user;
    }

    [Fact]
    public async Task CreateAsync_creates_notification_and_queues_its_email()
    {
        var notification = await _sut.CreateAsync(
            _recipientId,
            NotificationType.Mention,
            "Te mencionaron",
            "Alguien te mencionó.",
            _actorId);

        Assert.Single(_notificationRepository.Notifications);
        Assert.Equal(NotificationType.Mention, notification.Type);
        Assert.False(notification.IsRead);

        var email = Assert.Single(_notificationRepository.Emails);
        Assert.Equal("recipient@example.com", email.Recipient);
        Assert.Equal("Te mencionaron", email.Subject);
        Assert.Equal(1, _emailQueue.AddedCount);
    }

    [Fact]
    public async Task CreateAsync_skips_email_when_disabled()
    {
        var preferences = NotificationPreference.CreateDefault(_recipientId);

        preferences.Update(
            emailEnabled: false,
            emailForMentions: true,
            emailForInvitations: true,
            emailForTeamActivity: true);

        _notificationRepository.Preferences.Add(preferences);

        await _sut.CreateAsync(
            _recipientId,
            NotificationType.Mention,
            "Título",
            "Mensaje",
            _actorId);

        Assert.Empty(_notificationRepository.Emails);
        Assert.Equal(0, _emailQueue.AddedCount);
    }

    [Fact]
    public async Task CreateAsync_does_not_store_emails_when_sending_is_off()
    {
        _emailQueue.IsEnabled = false;

        await _sut.CreateAsync(
            _recipientId,
            NotificationType.Mention,
            "Título",
            "Mensaje",
            _actorId);

        Assert.Single(_notificationRepository.Notifications);
        Assert.Empty(_notificationRepository.Emails);
    }

    [Fact]
    public async Task GetPreferencesAsync_returns_defaults_when_missing()
    {
        var preferences = await _sut.GetPreferencesAsync(_recipientId);

        Assert.True(preferences.EmailEnabled);
        Assert.True(preferences.EmailForMentions);
        Assert.True(preferences.EmailForInvitations);
        Assert.True(preferences.EmailForTeamActivity);
    }

    [Fact]
    public async Task UpdatePreferencesAsync_persists_preferences()
    {
        var response = await _sut.UpdatePreferencesAsync(
            _recipientId,
            new UpdateNotificationPreferencesRequest(
                EmailEnabled: true,
                EmailForMentions: false,
                EmailForInvitations: true,
                EmailForTeamActivity: false));

        Assert.False(response.EmailForMentions);
        Assert.False(response.EmailForTeamActivity);

        var stored = Assert.Single(_notificationRepository.Preferences);
        Assert.Equal(_recipientId, stored.UserId);
    }

    [Fact]
    public async Task UpdatePreferencesAsync_keeps_the_preferences_that_are_missing()
    {
        var request = new UpdateNotificationPreferencesRequest(true, true, true, true);

        await _sut.UpdatePreferencesAsync(
            _recipientId,
            request with { EmailForComments = false });
        var response = await _sut.UpdatePreferencesAsync(_recipientId, request);

        Assert.True(response.EmailForAssignments);
        Assert.False(response.EmailForComments);
        Assert.True(response.EmailForDueDates);
    }

    [Theory]
    [InlineData(NotificationType.TaskAssigned)]
    [InlineData(NotificationType.TaskComment)]
    [InlineData(NotificationType.TaskDue)]
    public async Task AddAsync_respects_the_preferences_of_each_person(NotificationType type)
    {
        var preferences = NotificationPreference.CreateDefault(_recipientId);
        preferences.Update(
            true,
            true,
            true,
            true,
            emailForAssignments: type != NotificationType.TaskAssigned,
            emailForComments: type != NotificationType.TaskComment,
            emailForDueDates: type != NotificationType.TaskDue);
        _notificationRepository.Preferences.Add(preferences);

        await _sut.AddAsync(
            [_recipientId, _actorId],
            new NewNotification(type, "Título", "Mensaje"));

        Assert.Equal(2, _notificationRepository.Notifications.Count);
        Assert.Equal(
            "actor@example.com",
            Assert.Single(_notificationRepository.Emails).Recipient);

        // Los correos no salen hasta que se confirma la transacción.
        Assert.Equal(0, _emailQueue.AddedCount);
        _sut.Deliver();
        _sut.Deliver();
        Assert.Equal(1, _emailQueue.AddedCount);
    }

    [Fact]
    public async Task MarkAsReadAsync_marks_notification_as_read()
    {
        var notification = await _sut.CreateAsync(
            _recipientId,
            NotificationType.System,
            "Título",
            "Mensaje");

        var response = await _sut.MarkAsReadAsync(_recipientId, notification.Id);

        Assert.True(response.IsRead);
        Assert.NotNull(response.ReadAt);
    }

    [Fact]
    public async Task MarkAsReadAsync_throws_when_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.MarkAsReadAsync(_recipientId, Guid.NewGuid()));
    }

    [Fact]
    public async Task GetUnreadCountAsync_returns_unread_count()
    {
        await _sut.CreateAsync(
            _recipientId,
            NotificationType.System,
            "Uno",
            "Mensaje");

        await _sut.CreateAsync(
            _recipientId,
            NotificationType.System,
            "Dos",
            "Mensaje");

        var unread = await _sut.GetUnreadCountAsync(_recipientId);

        Assert.Equal(2, unread.Count);
    }

    [Fact]
    public async Task MarkAllAsReadAsync_marks_every_notification()
    {
        await _sut.CreateAsync(
            _recipientId,
            NotificationType.System,
            "Uno",
            "Mensaje");

        await _sut.CreateAsync(
            _recipientId,
            NotificationType.System,
            "Dos",
            "Mensaje");

        await _sut.MarkAllAsReadAsync(_recipientId);

        Assert.All(
            _notificationRepository.Notifications,
            notification => Assert.True(notification.IsRead));
    }

    [Fact]
    public async Task DeleteAsync_removes_notification()
    {
        var notification = await _sut.CreateAsync(
            _recipientId,
            NotificationType.System,
            "Título",
            "Mensaje");

        await _sut.DeleteAsync(_recipientId, notification.Id);

        Assert.Empty(_notificationRepository.Notifications);
    }

    [Fact]
    public async Task GetAsync_rejects_invalid_page_size()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.GetAsync(
                _recipientId,
                new NotificationQuery { PageSize = 0 }));
    }

    [Fact]
    public async Task New_notifications_are_announced_only_when_delivered()
    {
        await _sut.AddAsync(
            [_recipientId, _actorId],
            new NewNotification(NotificationType.TaskDue, "Título", "Mensaje"));
        Assert.Empty(_realtime.UserChanges);

        _sut.Deliver();
        _sut.Deliver();

        var (userIds, change) = Assert.Single(_realtime.UserChanges);
        Assert.Equal(RealtimeEventType.Notifications, change.Type);
        Assert.Equal(
            new HashSet<Guid> { _recipientId, _actorId },
            userIds.ToHashSet());
    }

    [Fact]
    public async Task Reading_and_deleting_are_announced_to_their_owner()
    {
        var notification = await _sut.CreateAsync(
            _recipientId,
            NotificationType.System,
            "Título",
            "Mensaje");
        _realtime.UserChanges.Clear();

        await _sut.MarkAsReadAsync(_recipientId, notification.Id);
        // Ya estaba leída, así que nada cambió.
        await _sut.MarkAsReadAsync(_recipientId, notification.Id);
        await _sut.MarkAllAsReadAsync(_recipientId);
        await _sut.DeleteAsync(_recipientId, notification.Id);

        Assert.Equal(3, _realtime.UserChanges.Count);
        Assert.All(
            _realtime.UserChanges,
            item => Assert.Equal([_recipientId], item.UserIds));
    }
}
