using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Checklists;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class TaskChecklistServiceTests
{
    private readonly FakeTaskRepository _tasks = new();
    private readonly FakeTaskChecklistRepository _checklists = new();
    private readonly FakeRealtimeNotifier _realtime = new();
    private readonly TaskChecklistService _sut;
    private readonly Guid _userId = Guid.NewGuid();
    private readonly TaskItem _task;

    public TaskChecklistServiceTests()
    {
        _sut = new TaskChecklistService(_checklists, _tasks, _realtime);
        _task = TaskItem.Create(_userId, TaskTitle.Create("T"));
        _tasks.Tasks.Add(_task);
    }

    private Task<ChecklistResponse> Create(string name = "Pasos")
        => _sut.CreateAsync(_userId, _task.Id, new CreateChecklistRequest(name));

    private Task<ChecklistItemResponse> Add(Guid checklistId, string text)
        => _sut.AddItemAsync(_userId, _task.Id, checklistId, new AddChecklistItemRequest(text));

    private Task<ChecklistItemResponse> Update(Guid checklistId, Guid itemId, UpdateChecklistItemRequest request)
        => _sut.UpdateItemAsync(_userId, _task.Id, checklistId, itemId, request);

    private async Task<IEnumerable<string>> GetTexts()
        => (await _sut.GetAsync(_userId, _task.Id)).SelectMany(list => list.Items).Select(item => item.Text);

    [Fact]
    public async Task Lists_can_be_created_renamed_reordered_and_deleted()
    {
        var first = await Create(" Primera ");
        await Create("Segunda");
        var third = await Create("Tercera");

        await _sut.UpdateAsync(_userId, _task.Id, third.Id, new UpdateChecklistRequest("Inicio", 0));
        await _sut.DeleteAsync(_userId, _task.Id, first.Id);

        Assert.Equal(
            [("Inicio", 0), ("Segunda", 1)],
            (await _sut.GetAsync(_userId, _task.Id)).Select(list => (list.Name, list.Position)));
        Assert.Equal(5, _realtime.TeamChanges.Count);
    }

    [Fact]
    public async Task Items_can_be_added_moved_and_deleted()
    {
        var list = await Create();
        var a = await Add(list.Id, "A");
        await Add(list.Id, "B");
        var c = await Add(list.Id, " C ");

        await Update(list.Id, c.Id, new UpdateChecklistItemRequest(Position: 0));
        Assert.Equal(["C", "A", "B"], await GetTexts());

        await _sut.DeleteItemAsync(_userId, _task.Id, list.Id, a.Id);
        var items = Assert.Single(await _sut.GetAsync(_userId, _task.Id)).Items;
        Assert.Equal([("C", 0), ("B", 1)], items.Select(item => (item.Text, item.Position)));
    }

    [Fact]
    public async Task Updating_an_item_only_changes_what_was_sent()
    {
        var list = await Create();
        var item = await Add(list.Id, "A");

        await Update(list.Id, item.Id, new UpdateChecklistItemRequest(IsCompleted: true));
        var edited = await Update(list.Id, item.Id, new UpdateChecklistItemRequest(Text: "B"));

        Assert.Equal(("B", true, 0), (edited.Text, edited.IsCompleted, edited.Position));
    }

    [Fact]
    public async Task Invalid_data_is_rejected()
    {
        var list = await Create();
        var item = await Add(list.Id, "A");

        await Assert.ThrowsAsync<ArgumentException>(() => Create(" "));
        await Assert.ThrowsAsync<ArgumentException>(() => Add(list.Id, new string('a', 501)));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            Update(list.Id, item.Id, new UpdateChecklistItemRequest(Position: 1)));
        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.UpdateAsync(_userId, _task.Id, list.Id, new UpdateChecklistRequest("A", -1)));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Add(Guid.NewGuid(), "A"));
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Update(list.Id, Guid.NewGuid(), new UpdateChecklistItemRequest()));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetAsync(Guid.NewGuid(), _task.Id));
    }

    [Fact]
    public async Task A_task_has_a_limited_number_of_lists()
    {
        for (var index = 0; index < TaskChecklist.MaxPerTask; index++)
        {
            await Create($"Lista {index}");
        }

        await Assert.ThrowsAsync<ValidationException>(() => Create());
    }

    [Fact]
    public async Task A_viewer_can_only_read()
    {
        var list = await Create();
        _tasks.TeamRoles[_userId] = TeamRole.Viewer;

        Assert.Single(await _sut.GetAsync(_userId, _task.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => Create());
        await Assert.ThrowsAsync<ForbiddenException>(() => Add(list.Id, "A"));
    }

    [Fact]
    public async Task Task_responses_include_the_progress_of_all_lists()
    {
        var first = await Create();
        var second = await Create();
        var done = await Add(first.Id, "A");
        await Add(second.Id, "B");
        await Update(first.Id, done.Id, new UpdateChecklistItemRequest(IsCompleted: true));

        var task = await new TaskService(_tasks, checklistRepository: _checklists)
            .GetByIdAsync(_userId, _task.Id);

        Assert.Equal((2, 1), (task.ChecklistItemCount, task.CompletedChecklistItemCount));
    }
}
