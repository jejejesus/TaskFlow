using Services.Application.DTOs.Tasks;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskServiceCollaborationTests
{
    private readonly FakeTaskRepository _taskRepository = new();
    private readonly FakeTeamRepository _teamRepository = new();
    private readonly FakeActivityRepository _activityRepository = new();
    private readonly FakeMentionRepository _mentionRepository = new();
    private readonly FakeAuditLogRepository _auditLogRepository = new();
    private readonly FakeUserRepository _userRepository = new();
    private readonly FakeNotificationRepository _notificationRepository = new();
    private readonly FakeEmailQueue _emailQueue = new();
    private readonly TaskService _sut;

    private readonly Guid _actorId;
    private readonly Guid _mentionedId;
    private readonly Guid _teamId;
    private readonly Guid _projectId = Guid.NewGuid();

    public TaskServiceCollaborationTests()
    {
        var notificationService = new NotificationService(
            _notificationRepository,
            _userRepository,
            _emailQueue,
            new FakeRealtimeNotifier());

        var mentionService = new MentionService(
            _mentionRepository,
            _teamRepository,
            _taskRepository,
            _userRepository,
            notificationService);

        var activityService = new ActivityService(
            _activityRepository,
            _teamRepository);

        var auditLogService = new AuditLogService(
            _auditLogRepository,
            _teamRepository);

        _sut = new TaskService(
            _taskRepository,
            _teamRepository,
            activityService,
            mentionService,
            auditLogService,
            notificationService: new TaskNotificationService(
                notificationService,
                new FakeTaskFollowerRepository(_teamRepository),
                _userRepository));

        var actor = User.Create(
            Email.Create("carlos@example.com"),
            "hash",
            UserFullName.Create("Carlos", "Pérez"));

        var mentioned = User.Create(
            Email.Create("maria@example.com"),
            "hash",
            UserFullName.Create("María", "López"));

        _actorId = actor.Id;
        _mentionedId = mentioned.Id;

        _userRepository.Users.Add(actor);
        _userRepository.Users.Add(mentioned);

        var team = Team.Create(
            _actorId,
            TeamName.Create("Equipo"),
            "Descripción");

        _teamId = team.Id;

        _teamRepository.Teams.Add(team);
        _teamRepository.Memberships.Add(
            TeamMembership.Create(_teamId, _actorId, TeamRole.Admin));
        _teamRepository.Memberships.Add(
            TeamMembership.Create(_teamId, _mentionedId, TeamRole.Member));

        _taskRepository.ProjectExists = true;
        _taskRepository.ProjectTeamId = _teamId;
    }

    [Fact]
    public async Task CreateAsync_records_activity_audit_and_mentions()
    {
        var request = new CreateTaskRequest(
            "Revisar",
            "Hola @maria, revisa esto.",
            TaskPriority.Medium,
            null,
            _projectId);

        await _sut.CreateAsync(_actorId, request);

        var activity = Assert.Single(_activityRepository.Events);
        Assert.Equal(ActivityEventType.TaskCreated, activity.Type);
        Assert.Equal(_teamId, activity.TeamId);

        var audit = Assert.Single(_auditLogRepository.Entries);
        Assert.Equal(AuditAction.TaskCreated, audit.Action);

        var mention = Assert.Single(_mentionRepository.Mentions);
        Assert.Equal(_mentionedId, mention.MentionedUserId);

        var notification = Assert.Single(
            _notificationRepository.Notifications);
        Assert.Equal(NotificationType.Mention, notification.Type);
    }

    private CreateTaskRequest NewTask(params Guid[] assigneeIds) =>
        new("Revisar", null, TaskPriority.Medium, null, _projectId, AssigneeIds: assigneeIds);

    [Fact]
    public async Task Creating_notifies_the_assignees_except_the_actor()
    {
        var task = await _sut.CreateAsync(_actorId, NewTask(_actorId, _mentionedId));

        var notification = Assert.Single(_notificationRepository.Notifications);
        Assert.Equal(_mentionedId, notification.UserId);
        Assert.Equal(NotificationType.TaskAssigned, notification.Type);
        Assert.Equal(task.Id, notification.TaskId);
        Assert.Equal(_actorId, notification.ActorUserId);
        Assert.Equal("Carlos Pérez te asignó la tarea 'Revisar'.", notification.Message);
        Assert.Equal(1, _emailQueue.AddedCount);
    }

    [Fact]
    public async Task Assigning_and_mentioning_at_once_notifies_only_the_assignment()
    {
        await _sut.CreateAsync(
            _actorId,
            NewTask(_mentionedId) with { Description = "Hola @maria" });

        Assert.Single(_mentionRepository.Mentions);
        Assert.Equal(
            NotificationType.TaskAssigned,
            Assert.Single(_notificationRepository.Notifications).Type);
    }

    [Fact]
    public async Task Updating_notifies_only_new_assignees()
    {
        var task = await _sut.CreateAsync(_actorId, NewTask());

        async Task SaveAsync(string title, params Guid[] assigneeIds) =>
            await _sut.UpdateAsync(_actorId, task.Id, new UpdateTaskRequest(
                title, null, TaskPriority.Medium, null, _projectId, AssigneeIds: assigneeIds));

        await SaveAsync("Revisar", _mentionedId);
        Assert.Single(_notificationRepository.Notifications);

        await SaveAsync("Otro título", _mentionedId);
        await SaveAsync("Otro título");
        Assert.Single(_notificationRepository.Notifications);

        // Volver a asignarla es otro hecho.
        await SaveAsync("Otro título", _mentionedId);
        Assert.Equal(2, _notificationRepository.Notifications.Count);
    }

    [Fact]
    public async Task Personal_tasks_do_not_notify_assignments()
    {
        _taskRepository.ProjectTeamId = null;

        await _sut.CreateAsync(_actorId, NewTask(_actorId));

        Assert.Empty(_notificationRepository.Notifications);
    }
}
