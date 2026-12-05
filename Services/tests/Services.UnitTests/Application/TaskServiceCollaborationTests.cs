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
    private readonly FakeEmailSender _emailSender = new();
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
            _emailSender);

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
            auditLogService);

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
}
