using Services.Application.DTOs.DueReminders;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;

namespace Services.UnitTests.Fakes;

public sealed class FakeDueReminderRepository(
    FakeTaskRepository taskRepository,
    FakeUserRepository userRepository) : IDueReminderRepository
{
    public List<TaskDueReminder> Reminders { get; } = new();

    public Task<IReadOnlyList<DueReminderCandidate>> GetCandidatesAsync(DateTimeOffset from, DateTimeOffset to, Guid? taskId = null, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<DueReminderCandidate>>(taskRepository.Tasks
            .Where(task => task.DueDate >= from
                && task.DueDate <= to
                && task.Status != TaskCurrentStatus.Done
                && (taskId is null || task.Id == taskId))
            .SelectMany(task => task.Assignees.Select(assignee => new DueReminderCandidate(
                task.Id,
                task.Title.Value,
                task.ProjectId,
                task.Project?.TeamId,
                task.DueDate!.Value,
                assignee.UserId,
                userRepository.Users.Single(user => user.Id == assignee.UserId).TimeZone,
                Reminders
                    .Where(item => item.TaskId == task.Id
                        && item.UserId == assignee.UserId
                        && item.DueDate == task.DueDate)
                    .Select(item => item.Kind)
                    .ToList())))
            .ToList());

    public Task AddRangeAsync(IReadOnlyCollection<TaskDueReminder> reminders, CancellationToken cancellationToken = default)
    {
        Reminders.AddRange(reminders);
        return Task.CompletedTask;
    }
}
