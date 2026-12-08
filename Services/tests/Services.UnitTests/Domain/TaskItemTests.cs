using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class TaskItemTests
{
    private static TaskItem CreateTask(Guid? userId = null)
        => TaskItem.Create(userId ?? Guid.NewGuid(), TaskTitle.Create("Tarea"));

    [Fact]
    public void Create_sets_defaults()
    {
        var userId = Guid.NewGuid();
        var task = TaskItem.Create(userId, TaskTitle.Create("Tarea"), TaskDescription.Create("d"), TaskPriority.High);

        Assert.NotEqual(Guid.Empty, task.Id);
        Assert.Equal(userId, task.UserId);
        Assert.Equal("Tarea", task.Title.Value);
        Assert.Equal("d", task.Description?.Value);
        Assert.Equal(TaskCurrentStatus.Todo, task.Status);
        Assert.Equal(TaskPriority.High, task.Priority);
        Assert.Null(task.ProjectId);
    }

    [Fact]
    public void Create_rejects_empty_user_id()
    {
        Assert.Throws<ArgumentException>(() => TaskItem.Create(Guid.Empty, TaskTitle.Create("Tarea")));
    }

    [Fact]
    public void Create_rejects_invalid_priority()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TaskItem.Create(Guid.NewGuid(), TaskTitle.Create("T"), priority: (TaskPriority)999));
    }

    [Fact]
    public void ChangeStatus_updates_status()
    {
        var task = CreateTask();

        task.ChangeStatus(TaskCurrentStatus.Done);

        Assert.Equal(TaskCurrentStatus.Done, task.Status);
    }

    [Fact]
    public void ChangeStatus_rejects_invalid()
    {
        var task = CreateTask();

        Assert.Throws<ArgumentOutOfRangeException>(() => task.ChangeStatus((TaskCurrentStatus)999));
    }

    [Fact]
    public void UpdateDetails_replaces_values()
    {
        var task = CreateTask();

        task.UpdateDetails(TaskTitle.Create("Nuevo"), null, TaskPriority.Low, DateTimeOffset.UtcNow);

        Assert.Equal("Nuevo", task.Title.Value);
        Assert.Null(task.Description);
        Assert.Equal(TaskPriority.Low, task.Priority);
    }

    [Fact]
    public void AssignToProject_sets_and_clears()
    {
        var task = CreateTask();
        var projectId = Guid.NewGuid();

        task.AssignToProject(projectId);
        Assert.Equal(projectId, task.ProjectId);

        task.AssignToProject(null);
        Assert.Null(task.ProjectId);
    }

    [Fact]
    public void Create_and_assign_issue_number()
    {
        var task = TaskItem.Create(
            Guid.NewGuid(),
            TaskTitle.Create("Tarea"),
            issueNumber: 7);

        Assert.Equal(7, task.IssueNumber);

        task.AssignIssueNumber(null);
        Assert.Null(task.IssueNumber);

        Assert.Throws<ArgumentException>(() => task.AssignIssueNumber(0));
    }
}
