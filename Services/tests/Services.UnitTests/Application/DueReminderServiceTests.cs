using Microsoft.Extensions.Time.Testing;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class DueReminderServiceTests
{
    private const string Mexico = "America/Mexico_City";
    private const string Madrid = "Europe/Madrid";

    private readonly FakeTimeProvider _time = new();
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeNotificationRepository _notifications = new();
    private readonly FakeDueReminderRepository _reminders;
    private readonly DueReminderService _sut;

    public DueReminderServiceTests()
    {
        _reminders = new FakeDueReminderRepository(_tasks, _users);
        _sut = new DueReminderService(
            _reminders,
            _tasks,
            new NotificationService(
                _notifications,
                _users,
                new FakeEmailQueue(),
                new FakeRealtimeNotifier()),
            _time);
    }

    private Guid AddUser(string? timeZone)
    {
        var user = User.Create(Email.Create($"u{_users.Users.Count}@example.com"), "hash");

        if (timeZone is not null)
        {
            user.ChangeTimeZone(timeZone);
        }

        _users.Users.Add(user);
        return user.Id;
    }

    /// <summary>La web guarda la medianoche local de quien elige la fecha.</summary>
    private static DateTimeOffset At(string local, string timeZone = Mexico)
    {
        var date = DateTime.Parse(local, System.Globalization.CultureInfo.InvariantCulture);
        return new DateTimeOffset(
            date,
            TimeZoneInfo.FindSystemTimeZoneById(timeZone).GetUtcOffset(date));
    }

    private TaskItem AddTask(DateTimeOffset dueDate, params Guid[] assigneeIds)
    {
        var task = TaskItem.Create(
            assigneeIds.FirstOrDefault(Guid.NewGuid()),
            TaskTitle.Create("Informe"),
            dueDate: dueDate);
        task.SetAssignees(assigneeIds);
        _tasks.Tasks.Add(task);
        return task;
    }

    private async Task<IReadOnlyList<string>> RunAsync(DateTimeOffset now)
    {
        _time.AdjustTime(now);
        _notifications.Notifications.Clear();

        foreach (var taskId in await _sut.GetPendingTaskIdsAsync())
        {
            await _sut.SendAsync(taskId);
        }

        return _notifications.Notifications.Select(item => item.Message).ToList();
    }

    [Fact]
    public async Task Notifies_two_days_before_and_the_day_after_only_once_each()
    {
        AddTask(At("2026-12-29"), AddUser(Mexico));

        Assert.Empty(await RunAsync(At("2026-12-26 23:00")));
        Assert.Empty(await RunAsync(At("2026-12-27 07:59")));
        Assert.Equal(
            ["La tarea 'Informe' vence el 29 de diciembre."],
            await RunAsync(At("2026-12-27 08:00")));

        // Eliminar la notificación no hace que se repita.
        Assert.Empty(await RunAsync(At("2026-12-27 09:00")));
        Assert.Empty(await RunAsync(At("2026-12-29 20:00")));
        Assert.Empty(await RunAsync(At("2026-12-30 07:00")));
        Assert.Equal(
            ["La tarea 'Informe' venció el 29 de diciembre."],
            await RunAsync(At("2026-12-30 08:30")));
        Assert.Empty(await RunAsync(At("2026-12-31 08:30")));
    }

    [Fact]
    public async Task Notification_has_the_type_and_the_task()
    {
        var userId = AddUser(Mexico);
        var task = AddTask(At("2026-12-29"), userId);

        await RunAsync(At("2026-12-28 12:00"));

        var notification = Assert.Single(_notifications.Notifications);
        Assert.Equal(NotificationType.TaskDue, notification.Type);
        Assert.Equal(userId, notification.UserId);
        Assert.Equal(task.Id, notification.TaskId);
        Assert.Null(notification.ActorUserId);
        Assert.Single(_notifications.Emails);
    }

    [Fact]
    public async Task Each_person_is_notified_in_their_own_time_zone()
    {
        var mexico = AddUser(Mexico);
        var madrid = AddUser(Madrid);
        AddTask(At("2026-12-29"), mexico, madrid);

        // 8:00 en Madrid es la 1:00 en México.
        await RunAsync(At("2026-12-27 08:00", Madrid));
        Assert.Equal(madrid, Assert.Single(_notifications.Notifications).UserId);

        await RunAsync(At("2026-12-27 08:00"));
        Assert.Equal(mexico, Assert.Single(_notifications.Notifications).UserId);
    }

    [Fact]
    public async Task Date_is_the_local_day_of_each_person()
    {
        // Medianoche del 29 en Madrid todavía es 28 en México, igual que se ve en la web.
        AddTask(At("2026-12-29", Madrid), AddUser(Mexico), AddUser(Madrid));

        var messages = await RunAsync(At("2026-12-28 12:00"));

        Assert.Equal(
            [
                "La tarea 'Informe' vence el 28 de diciembre.",
                "La tarea 'Informe' vence el 29 de diciembre."
            ],
            messages);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Zona/Inexistente")]
    public async Task Without_a_valid_time_zone_it_uses_utc(string? timeZone)
    {
        var userId = AddUser(null);
        typeof(User).GetProperty(nameof(User.TimeZone))!
            .SetValue(_users.Users.Single(), timeZone);
        AddTask(At("2026-12-29"), userId);

        Assert.Empty(await RunAsync(At("2026-12-27 07:59", "UTC")));
        Assert.Equal(
            ["La tarea 'Informe' vence el 29 de diciembre."],
            await RunAsync(At("2026-12-27 08:00", "UTC")));
    }

    [Fact]
    public async Task Daylight_saving_changes_do_not_move_the_day()
    {
        // El 29 de marzo de 2026 Madrid adelanta el reloj.
        AddTask(At("2026-03-30", Madrid), AddUser(Madrid));

        Assert.Empty(await RunAsync(At("2026-03-28 07:59", Madrid)));
        Assert.Single(await RunAsync(At("2026-03-28 08:00", Madrid)));
        Assert.Empty(await RunAsync(At("2026-03-31 07:59", Madrid)));
        Assert.Single(await RunAsync(At("2026-03-31 08:00", Madrid)));
    }

    [Fact]
    public async Task Changing_the_date_starts_over_with_the_new_one()
    {
        var task = AddTask(At("2026-12-29"), AddUser(Mexico));
        Assert.Single(await RunAsync(At("2026-12-28 12:00")));

        task.UpdateDetails(task.Title, null, task.Priority, At("2027-01-05"));
        Assert.Empty(await RunAsync(At("2026-12-30 12:00")));
        Assert.Equal(
            ["La tarea 'Informe' vence el 5 de enero."],
            await RunAsync(At("2027-01-03 12:00")));
    }

    [Fact]
    public async Task Finished_tasks_are_not_notified_unless_reopened()
    {
        var task = AddTask(At("2026-12-29"), AddUser(Mexico));
        task.ChangeStatus(TaskCurrentStatus.Done);
        Assert.Empty(await RunAsync(At("2026-12-28 12:00")));

        task.ChangeStatus(TaskCurrentStatus.InProgress);
        Assert.Single(await RunAsync(At("2026-12-28 13:00")));
    }

    [Fact]
    public async Task Task_is_checked_again_before_sending()
    {
        var task = AddTask(At("2026-12-29"), AddUser(Mexico));
        _time.AdjustTime(At("2026-12-28 12:00"));
        var taskId = Assert.Single(await _sut.GetPendingTaskIdsAsync());

        task.ChangeStatus(TaskCurrentStatus.Done);

        Assert.Equal(0, await _sut.SendAsync(taskId));
        Assert.Empty(_notifications.Notifications);
    }

    [Fact]
    public async Task Late_start_sends_one_reminder_and_skips_old_tasks()
    {
        var userId = AddUser(Mexico);
        AddTask(At("2026-12-29"), userId);
        AddTask(At("2026-12-20"), userId);
        AddTask(At("2026-12-29"));

        Assert.Equal(
            ["La tarea 'Informe' venció el 29 de diciembre."],
            await RunAsync(At("2026-12-31 08:00")));
        Assert.Empty(await RunAsync(At("2027-01-01 08:00")));
    }
}
