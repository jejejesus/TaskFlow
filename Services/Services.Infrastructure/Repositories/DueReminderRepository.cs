using Microsoft.EntityFrameworkCore;
using Services.Application.DTOs.DueReminders;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class DueReminderRepository(
    AppDbContext dbContext
) : IDueReminderRepository
{
    public async Task<IReadOnlyList<DueReminderCandidate>> GetCandidatesAsync(
        DateTimeOffset from,
        DateTimeOffset to,
        Guid? taskId = null,
        CancellationToken cancellationToken = default)
    {
        var tasks = dbContext.Tasks.InActiveProjects().Where(
            task => task.DueDate >= from
                && task.DueDate <= to
                && task.Status != TaskCurrentStatus.Done);

        if (taskId.HasValue)
        {
            tasks = tasks.Where(task => task.Id == taskId.Value);
        }

        var candidates = await (
                from task in tasks
                from assignee in task.Assignees
                select new
                {
                    task.Id,
                    Title = task.Title.Value,
                    task.ProjectId,
                    TeamId = task.Project == null ? null : task.Project.TeamId,
                    DueDate = task.DueDate!.Value,
                    assignee.UserId,
                    assignee.User!.TimeZone,
                    SentKinds = dbContext.TaskDueReminders
                        .Where(reminder => reminder.TaskId == task.Id
                            && reminder.UserId == assignee.UserId
                            && reminder.DueDate == task.DueDate)
                        .Select(reminder => reminder.Kind)
                        .ToList()
                })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return candidates
            .Select(item => new DueReminderCandidate(
                item.Id,
                item.Title,
                item.ProjectId,
                item.TeamId,
                item.DueDate,
                item.UserId,
                item.TimeZone,
                item.SentKinds))
            .ToList();
    }

    public async Task AddRangeAsync(
        IReadOnlyCollection<TaskDueReminder> reminders,
        CancellationToken cancellationToken = default)
    {
        dbContext.TaskDueReminders.AddRange(reminders);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
