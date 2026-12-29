using Services.Application.DTOs.History;

namespace Services.Application.Interfaces.Services;

public interface ITaskHistoryService
{
    Task<TaskHistoryPageResponse> GetAsync(
        Guid userId,
        Guid taskId,
        TaskHistoryQuery query,
        CancellationToken cancellationToken = default);
}
