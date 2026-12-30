using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Links;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskLinkServiceTests
{
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeTaskLinkRepository _links = new();
    private readonly FakeTaskHistoryRepository _history = new();
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly TaskLinkService _sut;
    private readonly Guid _userId = Guid.NewGuid();

    public TaskLinkServiceTests()
    {
        _sut = new TaskLinkService(_links, _tasks, _history, _realtime);
    }

    private Guid Create(string title)
    {
        var task = TaskItem.Create(_userId, TaskTitle.Create(title));
        _tasks.Tasks.Add(task);

        return task.Id;
    }

    private Task<TaskLinkResponse> Link(Guid id, Guid otherId, TaskLinkType type = TaskLinkType.RelatedTo)
        => _sut.AddAsync(_userId, id, new AddTaskLinkRequest(type, otherId));

    private async Task<(TaskLinkType, string)> GetOnly(Guid id)
    {
        var link = Assert.Single(await _sut.GetAsync(_userId, id));

        return (link.Type, link.Task.Title);
    }

    [Fact]
    public async Task A_link_is_seen_and_removed_from_both_tasks()
    {
        var a = Create("A");
        var b = Create("B");

        var link = await Link(a, b);

        Assert.Equal((TaskLinkType.RelatedTo, "B"), await GetOnly(a));
        Assert.Equal((TaskLinkType.RelatedTo, "A"), await GetOnly(b));

        await _sut.RemoveAsync(_userId, b, link.Id);

        Assert.Empty(_links.Links);
        Assert.Equal(4, _history.Entries.Count);
        Assert.All(
            _history.Entries,
            entry => Assert.Equal(TaskField.RelatedTo, Assert.Single(entry.Changes).Field));
        Assert.Equal([a, b, a, b], _realtime.TeamChanges.Select(item => item.Change.TaskId!.Value));
    }

    [Theory]
    [InlineData(TaskLinkType.DuplicateOf, TaskLinkType.DuplicatedBy)]
    [InlineData(TaskLinkType.DuplicatedBy, TaskLinkType.DuplicateOf)]
    public async Task A_duplicate_has_a_direction(TaskLinkType type, TaskLinkType opposite)
    {
        var a = Create("A");
        var b = Create("B");

        await Link(a, b, type);

        Assert.Equal((type, "B"), await GetOnly(a));
        Assert.Equal((opposite, "A"), await GetOnly(b));
    }

    [Fact]
    public async Task Repeated_and_self_links_are_rejected()
    {
        var a = Create("A");
        var b = Create("B");
        await Link(a, b);

        await Assert.ThrowsAsync<ValidationException>(() => Link(a, a));
        await Assert.ThrowsAsync<ValidationException>(() => Link(a, b));
        await Assert.ThrowsAsync<ValidationException>(() => Link(b, a, TaskLinkType.DuplicateOf));
        await Assert.ThrowsAsync<ValidationException>(() => Link(a, Create("C"), (TaskLinkType)9));
    }

    [Fact]
    public async Task A_duplicate_has_one_original_that_is_not_a_duplicate()
    {
        var a = Create("A");
        var b = Create("B");
        var c = Create("C");
        await Link(a, b, TaskLinkType.DuplicateOf);

        var second = await Assert.ThrowsAsync<ValidationException>(
            () => Link(a, c, TaskLinkType.DuplicateOf));
        var chained = await Assert.ThrowsAsync<ValidationException>(
            () => Link(c, a, TaskLinkType.DuplicateOf));
        var original = await Assert.ThrowsAsync<ValidationException>(
            () => Link(b, c, TaskLinkType.DuplicateOf));

        Assert.Equal("'A' ya es una duplicada de 'B'. Quita antes ese vínculo.", second.Message);
        Assert.Equal("'A' ya es una duplicada de 'B'. Elige esa como original.", chained.Message);
        Assert.Equal("'B' ya es la original de 'A'. Quita antes ese vínculo.", original.Message);
        await Link(c, b, TaskLinkType.DuplicateOf);
        await Link(a, c);
    }

    [Fact]
    public async Task Tasks_without_access_or_from_another_space_are_rejected()
    {
        var task = Create("A");
        var other = TaskItem.Create(Guid.NewGuid(), TaskTitle.Create("Ajena"));
        _tasks.Tasks.Add(other);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => Link(task, other.Id));

        _tasks.TeamUserIds.Add(_userId);
        await Assert.ThrowsAsync<ValidationException>(() => Link(task, other.Id));
    }

    [Fact]
    public async Task A_viewer_cannot_change_links()
    {
        var a = Create("A");
        var b = Create("B");
        var link = await Link(a, b);
        _tasks.TeamRoles[_userId] = TeamRole.Viewer;

        await Assert.ThrowsAsync<ForbiddenException>(() => Link(b, a));
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.RemoveAsync(_userId, a, link.Id));
    }

    [Fact]
    public async Task Deleting_a_task_records_the_removed_link_in_the_other()
    {
        var a = Create("A");
        var b = Create("B");
        await Link(a, b, TaskLinkType.DuplicateOf);
        _history.Entries.Clear();
        _realtime.TeamChanges.Clear();

        await new TaskService(
                _tasks,
                realtimeNotifier: _realtime,
                historyRepository: _history,
                linkRepository: _links)
            .DeleteAsync(_userId, a);

        Assert.Single(_links.Links);
        Assert.Empty(await _sut.GetAsync(_userId, b));
        var entry = Assert.Single(_history.Entries);
        var change = Assert.Single(entry.Changes);
        Assert.Equal(
            (b, TaskField.DuplicatedBy, "A", null),
            (entry.TaskId, change.Field, change.OldValue, change.NewValue));
        Assert.Equal([a, b], _realtime.TeamChanges.Select(item => item.Change.TaskId!.Value));
    }
}
