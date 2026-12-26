using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

public sealed record TaskResponse(
    Guid Id,
    string Title,
    string? Description,
    TaskCurrentStatus Status,
    Guid? StatusId,
    string StatusName,
    string StatusColor,
    TaskPriority Priority,
    DateTimeOffset? DueDate,
    Guid? ProjectId,
    string? ProjectName,
    string? ProjectColor,
    Guid? ListId,
    string? ListName,
    Guid CreatedById,
    string? CreatedByName,
    IReadOnlyList<TaskAssigneeResponse> Assignees,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);