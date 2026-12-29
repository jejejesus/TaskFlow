using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class TaskItemDatesTests
{
    private static TaskItem Create(TaskCurrentStatus group = TaskCurrentStatus.Todo)
        => TaskItem.Create(Guid.NewGuid(), TaskTitle.Create("T"), group: group);

    /// <summary>Como quedaron las tareas que ya existían al agregar las fechas.</summary>
    private static TaskItem CreateWithoutDates(TaskCurrentStatus group)
    {
        var task = Create(group);
        typeof(TaskItem).GetProperty(nameof(TaskItem.StartedAt))!.SetValue(task, null);
        typeof(TaskItem).GetProperty(nameof(TaskItem.CompletedAt))!.SetValue(task, null);
        return task;
    }

    [Fact]
    public void A_pending_task_has_no_dates()
    {
        var task = Create();

        Assert.Null(task.StartedAt);
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public void Starting_and_finishing_set_each_date_once()
    {
        var task = Create();

        task.ChangeStatus(TaskCurrentStatus.InProgress);
        var startedAt = task.StartedAt;
        Assert.NotNull(startedAt);
        Assert.Null(task.CompletedAt);

        task.ChangeStatus(TaskCurrentStatus.Done);
        var completedAt = task.CompletedAt;
        Assert.Equal(startedAt, task.StartedAt);
        Assert.NotNull(completedAt);

        task.ChangeStatus(TaskCurrentStatus.Done);
        Assert.Equal(completedAt, task.CompletedAt);
    }

    [Theory]
    [InlineData(TaskCurrentStatus.Todo)]
    [InlineData(TaskCurrentStatus.InProgress)]
    public void Reopening_clears_only_the_completion(TaskCurrentStatus group)
    {
        var task = Create(TaskCurrentStatus.Done);
        var startedAt = task.StartedAt;

        task.ChangeStatus(group);
        Assert.Equal(startedAt, task.StartedAt);
        Assert.Null(task.CompletedAt);

        task.ChangeStatus(TaskCurrentStatus.InProgress);
        Assert.Equal(startedAt, task.StartedAt);
    }

    [Fact]
    public void Finishing_a_pending_task_sets_both_dates()
    {
        var task = Create();

        task.ChangeStatus(TaskCurrentStatus.Done);

        Assert.NotNull(task.StartedAt);
        Assert.Equal(task.StartedAt, task.CompletedAt);
    }

    [Fact]
    public void An_unknown_start_is_not_invented()
    {
        var active = CreateWithoutDates(TaskCurrentStatus.InProgress);
        active.ChangeStatus(TaskCurrentStatus.Done);
        Assert.Null(active.StartedAt);
        Assert.NotNull(active.CompletedAt);

        var done = CreateWithoutDates(TaskCurrentStatus.Done);
        done.ChangeStatus(TaskCurrentStatus.InProgress);
        Assert.Null(done.StartedAt);
    }
}
