using Services.Application.DTOs.Checklists;

namespace Services.Application.Interfaces.Services;

public interface ITaskChecklistService
{
    Task<IReadOnlyList<ChecklistResponse>> GetAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default);

    Task<ChecklistResponse> CreateAsync(
        Guid userId,
        Guid taskId,
        CreateChecklistRequest request,
        CancellationToken cancellationToken = default);

    Task<ChecklistResponse> UpdateAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        UpdateChecklistRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        CancellationToken cancellationToken = default);

    Task<ChecklistItemResponse> AddItemAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        AddChecklistItemRequest request,
        CancellationToken cancellationToken = default);

    Task<ChecklistItemResponse> UpdateItemAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        Guid itemId,
        UpdateChecklistItemRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteItemAsync(
        Guid userId,
        Guid taskId,
        Guid checklistId,
        Guid itemId,
        CancellationToken cancellationToken = default);
}
