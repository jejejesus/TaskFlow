using Services.Application.DTOs;
using Services.Application.DTOs.Activity;

namespace Services.Application.Interfaces.Services;

public interface IActivityService
{
    Task RecordAsync(
        ActivityEventRequest request,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<ActivityEventResponse>> GetFeedAsync(
        Guid userId,
        ActivityFeedQuery query,
        CancellationToken cancellationToken = default);
}
