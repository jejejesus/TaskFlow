using Services.Domain.Enums;

namespace Services.Application.DTOs.Teams;

public sealed record TeamResponse(
    Guid Id,
    string Name,
    string? Description,
    Guid OwnerId,
    TeamRole CurrentUserRole,
    int MemberCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
