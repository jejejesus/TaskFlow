using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class MentionServiceTests
{
    private readonly FakeMentionRepository _mentionRepository = new();
    private readonly FakeTeamRepository _teamRepository = new();
    private readonly FakeTaskRepository _taskRepository = new();
    private readonly FakeUserRepository _userRepository = new();
    private readonly FakeNotificationRepository _notificationRepository = new();
    private readonly FakeEmailQueue _emailQueue = new();
    private readonly MentionService _sut;

    private readonly Guid _actorId;
    private readonly Guid _mentionedId;
    private readonly Guid _teamId;

    public MentionServiceTests()
    {
        var notificationService = new NotificationService(
            _notificationRepository,
            _userRepository,
            _emailQueue,
            new FakeRealtimeNotifier());

        _sut = new MentionService(
            _mentionRepository,
            _teamRepository,
            _taskRepository,
            _userRepository,
            notificationService);

        var actor = AddUser("carlos@example.com", "Carlos", "Pérez");
        var mentioned = AddUser("maria@example.com", "María", "López");

        _actorId = actor.Id;
        _mentionedId = mentioned.Id;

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
    }

    private User AddUser(string email, string name, string surname)
    {
        var user = User.Create(
            Email.Create(email),
            "hash",
            UserFullName.Create(name, surname));

        _userRepository.Users.Add(user);

        return user;
    }

    private TaskItem CreateTaskAndStore(string description)
    {
        var task = TaskItem.Create(
            _actorId,
            TaskTitle.Create("Tarea"),
            TaskDescription.Create(description));

        _taskRepository.Tasks.Add(task);

        return task;
    }

    [Fact]
    public async Task ProcessMentionsAsync_creates_mention_and_notification()
    {
        var task = CreateTaskAndStore("Hola @maria, revisa esto.");

        var notified = await _sut.ProcessMentionsAsync(
            _actorId,
            task.Id,
            task.Title.Value,
            _teamId,
            task.Description!.Value);

        Assert.Equal(new[] { _mentionedId }, notified);
        Assert.Single(_mentionRepository.Mentions);
        Assert.Single(_notificationRepository.Notifications);
        Assert.Equal(
            NotificationType.Mention,
            _notificationRepository.Notifications[0].Type);
    }

    [Fact]
    public async Task ProcessMentionsAsync_ignores_unknown_handles()
    {
        var task = CreateTaskAndStore("Hola @desconocido.");

        var notified = await _sut.ProcessMentionsAsync(
            _actorId,
            task.Id,
            task.Title.Value,
            _teamId,
            task.Description!.Value);

        Assert.Empty(notified);
        Assert.Empty(_mentionRepository.Mentions);
    }

    [Fact]
    public async Task ProcessMentionsAsync_does_not_duplicate_mentions()
    {
        var task = CreateTaskAndStore("Hola @maria.");

        await _sut.ProcessMentionsAsync(
            _actorId,
            task.Id,
            task.Title.Value,
            _teamId,
            task.Description!.Value);

        var notified = await _sut.ProcessMentionsAsync(
            _actorId,
            task.Id,
            task.Title.Value,
            _teamId,
            task.Description!.Value);

        Assert.Empty(notified);
        Assert.Single(_mentionRepository.Mentions);
    }

    [Fact]
    public async Task ProcessMentionsAsync_skips_self_mention()
    {
        var task = CreateTaskAndStore("Hola @carlos.");

        var notified = await _sut.ProcessMentionsAsync(
            _actorId,
            task.Id,
            task.Title.Value,
            _teamId,
            task.Description!.Value);

        Assert.Empty(notified);
        Assert.Empty(_mentionRepository.Mentions);
    }

    [Fact]
    public async Task ProcessMentionsAsync_forbids_non_member()
    {
        var task = CreateTaskAndStore("Hola @maria.");

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.ProcessMentionsAsync(
                Guid.NewGuid(),
                task.Id,
                task.Title.Value,
                _teamId,
                task.Description!.Value));
    }

    [Fact]
    public async Task SearchAsync_returns_matching_team_members()
    {
        var result = await _sut.SearchAsync(_actorId, _teamId, "mar");

        var suggestion = Assert.Single(result);
        Assert.Equal(_mentionedId, suggestion.UserId);
        Assert.Equal("maria", suggestion.MentionHandle);
    }

    [Fact]
    public async Task GetForTaskAsync_returns_task_mentions()
    {
        var task = CreateTaskAndStore("Hola @maria.");

        await _sut.ProcessMentionsAsync(
            _actorId,
            task.Id,
            task.Title.Value,
            _teamId,
            task.Description!.Value);

        var mentions = await _sut.GetForTaskAsync(_actorId, task.Id);

        var mention = Assert.Single(mentions);
        Assert.Equal(_mentionedId, mention.MentionedUserId);
        Assert.Equal(_actorId, mention.MentionedByUserId);
    }
}
