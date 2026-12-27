using Services.Application.DTOs.Realtime;
using Services.Application.DTOs.Comments;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;
using System.ComponentModel.DataAnnotations;

namespace Services.UnitTests.Application;

public class CommentServiceTests
{
    private readonly FakeUserRepository _userRepository = new();
    private readonly FakeCommentRepository _commentRepository;
    private readonly FakeTaskRepository _taskRepository = new();
    private readonly FakeTeamRepository _teamRepository = new();
    private readonly FakeMentionRepository _mentionRepository = new();
    private readonly FakeActivityRepository _activityRepository = new();
    private readonly FakeAuditLogRepository _auditLogRepository = new();
    private readonly FakeNotificationRepository _notificationRepository = new();
    private readonly FakeEmailQueue _emailQueue = new();
    private readonly FakeStoredFileRepository _fileRepository = new();
    private readonly FakeTaskFollowerRepository _followerRepository;
    private readonly MentionService _mentionService;
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly CommentService _sut;

    private readonly Guid _teamId;
    private readonly Guid _adminId;
    private readonly Guid _memberId;
    private readonly Guid _otherMemberId;
    private readonly Guid _viewerId;
    private readonly TaskItem _task;

    public CommentServiceTests()
    {
        _commentRepository = new FakeCommentRepository(_userRepository);
        _followerRepository = new FakeTaskFollowerRepository(_teamRepository);
        var notificationService = new NotificationService(
            _notificationRepository,
            _userRepository,
            _emailQueue,
            _realtime);
        _mentionService = new MentionService(
            _mentionRepository,
            _teamRepository,
            _taskRepository,
            _userRepository,
            notificationService);
        _sut = new CommentService(
            _commentRepository,
            _taskRepository,
            _teamRepository,
            _fileRepository,
            new TaskFollowerService(_followerRepository, _taskRepository, _realtime),
            _mentionService,
            new TaskNotificationService(
                notificationService,
                _followerRepository,
                _userRepository),
            new ActivityService(_activityRepository, _teamRepository),
            new AuditLogService(_auditLogRepository, _teamRepository),
            _realtime);

        _adminId = AddUser("carlos@example.com", "Carlos");
        _memberId = AddUser("maria@example.com", "María");
        _otherMemberId = AddUser("luis@example.com", "Luis");
        _viewerId = AddUser("eva@example.com", "Eva");

        var team = Team.Create(_adminId, TeamName.Create("Equipo"), "Descripción");
        _teamId = team.Id;
        _teamRepository.Teams.Add(team);
        AddMember(_adminId, TeamRole.Admin);
        AddMember(_memberId, TeamRole.Member);
        AddMember(_otherMemberId, TeamRole.Member);
        AddMember(_viewerId, TeamRole.Viewer);

        var project = Project.Create(
            _adminId,
            ProjectName.Create("Proyecto"),
            teamId: _teamId);
        _task = TaskItem.Create(
            _adminId,
            TaskTitle.Create("Tarea"),
            projectId: project.Id);
        typeof(TaskItem).GetProperty(nameof(TaskItem.Project))!.SetValue(_task, project);
        _taskRepository.Tasks.Add(_task);
    }

    private Guid AddUser(string email, string name)
    {
        var user = User.Create(
            Email.Create(email),
            "hash",
            UserFullName.Create(name, "Pérez"));

        _userRepository.Users.Add(user);

        return user.Id;
    }

    private void AddMember(Guid userId, TeamRole role)
    {
        _teamRepository.Memberships.Add(
            TeamMembership.Create(_teamId, userId, role));
        _taskRepository.TeamUserIds.Add(userId);
    }

    private Task<CommentResponse> CommentAsync(Guid userId, string body = "Hola")
    {
        return _sut.CreateAsync(userId, _task.Id, new SaveCommentRequest(body));
    }

    [Fact]
    public async Task CreateAsync_makes_the_author_a_follower_and_deleting_keeps_it()
    {
        var comment = await CommentAsync(_memberId);
        Assert.Equal([_memberId], _followerRepository.Following(_task.Id));

        await _sut.DeleteAsync(_memberId, _task.Id, comment.Id);
        Assert.Equal([_memberId], _followerRepository.Following(_task.Id));
    }

    [Fact]
    public async Task CreateAsync_saves_comment_and_records_activity_without_its_text()
    {
        var comment = await CommentAsync(_memberId, "  **Hola**  ");

        Assert.Equal("**Hola**", comment.Body);
        Assert.Equal("María Pérez", comment.AuthorName);
        Assert.Null(comment.EditedAt);
        Assert.True(comment.CanEdit);

        var activity = Assert.Single(_activityRepository.Events);
        Assert.Equal(ActivityEventType.TaskCommented, activity.Type);
        Assert.Equal("Comentó en la tarea 'Tarea'.", activity.Message);
        Assert.Empty(_auditLogRepository.Entries);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  \n ")]
    [InlineData("\0")]
    public async Task CreateAsync_rejects_empty_text(string? body)
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => CommentAsync(_memberId, body!));
    }

    [Fact]
    public async Task CreateAsync_limits_the_length()
    {
        await CommentAsync(_memberId, new string('a', TaskComment.MaxBodyLength));

        await Assert.ThrowsAsync<ArgumentException>(
            () => CommentAsync(_memberId, new string('a', TaskComment.MaxBodyLength + 1)));
    }

    private string AddImage(Guid taskId)
    {
        var file = StoredFile.CreateCommentImage(
            taskId, _memberId, "image/webp", 1, DateTimeOffset.UtcNow);
        _fileRepository.Files.Add(file);
        return $"![Imagen](/media/{file.Id})";
    }

    [Fact]
    public async Task Images_follow_the_text()
    {
        var first = AddImage(_task.Id);
        var second = AddImage(_task.Id);

        var response = await CommentAsync(_memberId, $"{first} {first} {second}");
        var comment = Assert.Single(_commentRepository.Comments);
        Assert.Equal(2, comment.Images.Count);

        await _sut.UpdateAsync(
            _memberId, _task.Id, response.Id, new SaveCommentRequest($"Solo {second}"));
        Assert.Contains(Assert.Single(comment.Images).FileId.ToString(), second);

        await _sut.UpdateAsync(
            _memberId, _task.Id, response.Id, new SaveCommentRequest("Nada"));
        Assert.Empty(comment.Images);
    }

    [Fact]
    public async Task Images_must_belong_to_the_task()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => CommentAsync(_memberId, AddImage(Guid.NewGuid())));
        await Assert.ThrowsAsync<ValidationException>(
            () => CommentAsync(_memberId, $"![x](/media/{Guid.NewGuid()})"));

        var photo = StoredFile.CreateProfilePhoto(
            _memberId, "image/webp", 1, DateTimeOffset.UtcNow);
        _fileRepository.Files.Add(photo);
        await Assert.ThrowsAsync<ValidationException>(
            () => CommentAsync(_memberId, $"![x](/media/{photo.Id})"));

        Assert.Empty(_commentRepository.Comments);
    }

    [Fact]
    public async Task Images_of_other_sites_are_ignored()
    {
        await CommentAsync(
            _memberId,
            $"![x](https://example.com/media/{Guid.NewGuid()}) y [y](/otra/media/{Guid.NewGuid()})");

        Assert.Empty(Assert.Single(_commentRepository.Comments).Images);
    }

    [Fact]
    public async Task Images_are_limited()
    {
        var images = Enumerable.Range(0, TaskComment.MaxImages + 1)
            .Select(_ => AddImage(_task.Id))
            .ToList();

        await CommentAsync(_memberId, string.Concat(images.Skip(1)));

        await Assert.ThrowsAsync<ArgumentException>(
            () => CommentAsync(_memberId, string.Concat(images)));
    }

    [Fact]
    public async Task Viewer_can_only_read()
    {
        var comment = await CommentAsync(_memberId);

        await Assert.ThrowsAsync<ForbiddenException>(() => CommentAsync(_viewerId));
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.AddReactionAsync(
            _viewerId, _task.Id, comment.Id, new AddReactionRequest("👍")));

        var page = await _sut.GetAsync(_viewerId, _task.Id, new CommentQuery());
        var item = Assert.Single(page.Items);
        Assert.False(item.CanEdit);
        Assert.False(item.CanDelete);
    }

    [Fact]
    public async Task Author_who_becomes_viewer_cannot_change_their_comments()
    {
        var comment = await CommentAsync(_memberId);
        _teamRepository.Memberships.RemoveAll(item => item.UserId == _memberId);
        AddMember(_memberId, TeamRole.Viewer);

        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateAsync(
            _memberId, _task.Id, comment.Id, new SaveCommentRequest("Otro")));
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.DeleteAsync(
            _memberId, _task.Id, comment.Id));
    }

    [Fact]
    public async Task Person_without_access_gets_not_found()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => CommentAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetAsync(
            Guid.NewGuid(), _task.Id, new CommentQuery()));
    }

    [Fact]
    public async Task UpdateAsync_marks_as_edited_only_if_the_text_changes()
    {
        var comment = await CommentAsync(_memberId);

        var same = await _sut.UpdateAsync(
            _memberId, _task.Id, comment.Id, new SaveCommentRequest("Hola "));
        Assert.Null(same.EditedAt);

        var edited = await _sut.UpdateAsync(
            _memberId, _task.Id, comment.Id, new SaveCommentRequest("Adiós"));
        Assert.Equal("Adiós", edited.Body);
        Assert.NotNull(edited.EditedAt);
    }

    [Fact]
    public async Task UpdateAsync_is_only_for_the_author()
    {
        var comment = await CommentAsync(_memberId);

        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.UpdateAsync(
            _adminId, _task.Id, comment.Id, new SaveCommentRequest("Otro")));
    }

    [Fact]
    public async Task DeleteAsync_by_the_author_is_not_audited()
    {
        var comment = await CommentAsync(_memberId);

        await _sut.DeleteAsync(_memberId, _task.Id, comment.Id);

        Assert.Empty(_commentRepository.Comments);
        Assert.Empty(_auditLogRepository.Entries);
    }

    [Fact]
    public async Task DeleteAsync_of_another_person_is_only_for_admins_and_is_audited()
    {
        var comment = await CommentAsync(_memberId, "Texto privado");

        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.DeleteAsync(
            _otherMemberId, _task.Id, comment.Id));

        await _sut.DeleteAsync(_adminId, _task.Id, comment.Id);

        Assert.Empty(_commentRepository.Comments);
        var entry = Assert.Single(_auditLogRepository.Entries);
        Assert.Equal(AuditAction.CommentDeleted, entry.Action);
        Assert.Equal(
            "Eliminó un comentario de María Pérez en la tarea 'Tarea'.",
            entry.Description);
    }

    [Fact]
    public async Task Comment_of_another_task_is_not_found()
    {
        var comment = await CommentAsync(_memberId);
        var otherTask = TaskItem.Create(_memberId, TaskTitle.Create("Personal"));
        _taskRepository.Tasks.Add(otherTask);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.DeleteAsync(
            _memberId, otherTask.Id, comment.Id));
    }

    [Fact]
    public async Task Mention_notifies_even_if_already_mentioned_in_the_task_or_another_comment()
    {
        await _mentionService.ProcessMentionsAsync(
            _adminId, _task.Id, "Tarea", _teamId, "Hola @maria");
        _notificationRepository.Notifications.Clear();

        await CommentAsync(_adminId, "@maria ¿puedes verlo?");
        await CommentAsync(_adminId, "@maria gracias, y @carlos también");

        Assert.Equal(2, _notificationRepository.Notifications.Count);
        Assert.All(_notificationRepository.Notifications, notification =>
        {
            Assert.Equal(_memberId, notification.UserId);
            Assert.Equal(NotificationType.Mention, notification.Type);
            Assert.Equal(
                "Carlos Pérez te mencionó en un comentario de la tarea 'Tarea'.",
                notification.Message);
        });
    }

    [Fact]
    public async Task UpdateAsync_notifies_only_people_who_were_not_mentioned()
    {
        var comment = await CommentAsync(_adminId, "@maria");
        _notificationRepository.Notifications.Clear();

        foreach (var body in new[] { "@maria @luis", "@luis", "@maria" })
        {
            await _sut.UpdateAsync(
                _adminId, _task.Id, comment.Id, new SaveCommentRequest(body));
        }

        var notification = Assert.Single(_notificationRepository.Notifications);
        Assert.Equal(_otherMemberId, notification.UserId);
    }

    private void Follow(params Guid[] userIds)
    {
        foreach (var userId in userIds)
        {
            var follower = TaskFollower.Create(_task.Id, userId);
            follower.SetFollowing(true);
            _followerRepository.Followers.Add(follower);
        }
    }

    [Fact]
    public async Task Comment_notifies_followers_but_not_its_author()
    {
        Follow(_adminId, _memberId, _viewerId);
        _followerRepository.Followers[0].SetFollowing(false);

        await CommentAsync(_memberId, "Texto privado");

        var notification = Assert.Single(_notificationRepository.Notifications);
        Assert.Equal(_viewerId, notification.UserId);
        Assert.Equal(NotificationType.TaskComment, notification.Type);
        Assert.Equal(_task.Id, notification.TaskId);
        Assert.Equal("María Pérez comentó en la tarea 'Tarea'.", notification.Message);
        Assert.Single(_notificationRepository.Emails);
        Assert.Equal(1, _emailQueue.AddedCount);
    }

    [Fact]
    public async Task Mentioned_follower_gets_only_the_mention()
    {
        Follow(_adminId, _otherMemberId);

        await CommentAsync(_memberId, "Hola @carlos");

        Assert.Equal(
            [(_adminId, NotificationType.Mention), (_otherMemberId, NotificationType.TaskComment)],
            _notificationRepository.Notifications.Select(item => (item.UserId, item.Type)));
        Assert.Equal(1, _emailQueue.AddedCount);
    }

    [Fact]
    public async Task Editing_or_reacting_does_not_notify_followers()
    {
        var comment = await CommentAsync(_memberId);
        Follow(_adminId);

        await _sut.UpdateAsync(
            _memberId, _task.Id, comment.Id, new SaveCommentRequest("Otro"));
        await _sut.AddReactionAsync(
            _memberId, _task.Id, comment.Id, new AddReactionRequest("👍"));

        Assert.Empty(_notificationRepository.Notifications);
    }

    [Fact]
    public async Task Reactions_count_once_per_person_and_do_not_mark_as_edited()
    {
        var comment = await CommentAsync(_memberId);
        var like = new AddReactionRequest("👍");

        await _sut.AddReactionAsync(_memberId, _task.Id, comment.Id, like);
        await _sut.AddReactionAsync(_adminId, _task.Id, comment.Id, new AddReactionRequest("❤️"));
        await _sut.AddReactionAsync(_adminId, _task.Id, comment.Id, like);
        var response = await _sut.AddReactionAsync(_adminId, _task.Id, comment.Id, like);

        Assert.Equal(
            [
                new CommentReactionResponse("👍", 2, true),
                new CommentReactionResponse("❤️", 1, true)
            ],
            response.Reactions);
        Assert.Null(response.EditedAt);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            response = await _sut.RemoveReactionAsync(
                _adminId, _task.Id, comment.Id, "👍");
            Assert.Equal(new CommentReactionResponse("👍", 1, false), response.Reactions[0]);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("🚀")]
    [InlineData("<b>")]
    public async Task Reactions_reject_other_emojis(string? emoji)
    {
        var comment = await CommentAsync(_memberId);

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.AddReactionAsync(
            _memberId, _task.Id, comment.Id, new AddReactionRequest(emoji)));
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.RemoveReactionAsync(
            _memberId, _task.Id, comment.Id, emoji));
    }

    [Fact]
    public async Task GetAsync_pages_from_newest_to_oldest_even_if_a_comment_is_deleted()
    {
        for (var index = 1; index <= 5; index++)
        {
            _commentRepository.Comments.Add(TaskComment.Create(
                _task.Id,
                _memberId,
                $"{index}",
                DateTimeOffset.UnixEpoch.AddMinutes(index)));
        }

        var first = await _sut.GetAsync(_memberId, _task.Id, new CommentQuery(PageSize: 2));
        Assert.Equal(["5", "4"], first.Items.Select(item => item.Body));
        Assert.Equal(5, first.TotalCount);

        await _sut.DeleteAsync(_memberId, _task.Id, first.Items[1].Id);
        await CommentAsync(_memberId, "Nuevo");

        var second = await _sut.GetAsync(
            _memberId, _task.Id, new CommentQuery(first.NextCursor, 3));
        Assert.Equal(["3", "2", "1"], second.Items.Select(item => item.Body));
        Assert.Null(second.NextCursor);
    }

    [Theory]
    [InlineData("no-valido")]
    [InlineData("%%%")]
    public async Task GetAsync_rejects_invalid_cursor(string cursor)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.GetAsync(
            _memberId, _task.Id, new CommentQuery(cursor)));
    }

    [Fact]
    public async Task Owner_of_a_personal_task_can_comment_without_mentions()
    {
        var task = TaskItem.Create(_memberId, TaskTitle.Create("Personal"));
        _taskRepository.Tasks.Add(task);

        var comment = await _sut.CreateAsync(
            _memberId, task.Id, new SaveCommentRequest("Hola @carlos"));

        Assert.True(comment.CanDelete);
        Assert.Empty(_mentionRepository.Mentions);
        Assert.Empty(_notificationRepository.Notifications);
    }

    [Fact]
    public async Task Changes_are_announced_to_the_team_once_saved()
    {
        var comment = await CommentAsync(_memberId);

        Assert.All(_realtime.TeamChanges, item =>
        {
            Assert.Equal(_memberId, item.ActorUserId);
            Assert.Equal(_teamId, item.TeamId);
            Assert.Equal(_task.Id, item.Change.TaskId);
            Assert.Equal(_task.ProjectId, item.Change.ProjectId);
        });
        // Quien comenta empieza a seguir la tarea.
        Assert.Equal(
            [RealtimeEventType.Comments, RealtimeEventType.Followers],
            _realtime.TeamChanges.Select(item => item.Change.Type));

        _realtime.TeamChanges.Clear();
        await CommentAsync(_memberId, "Otra vez");
        await _sut.AddReactionAsync(_adminId, _task.Id, comment.Id, new AddReactionRequest("👍"));
        await _sut.DeleteAsync(_memberId, _task.Id, comment.Id);

        Assert.Equal(
            [RealtimeEventType.Comments, RealtimeEventType.Comments, RealtimeEventType.Comments],
            _realtime.TeamChanges.Select(item => item.Change.Type));
    }

    [Fact]
    public async Task Rejected_comments_are_not_announced()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => CommentAsync(_viewerId));

        Assert.Empty(_realtime.TeamChanges);
        Assert.Empty(_realtime.UserChanges);
    }
}
