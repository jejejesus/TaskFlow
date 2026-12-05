namespace Services.Application.DTOs.Users;

public sealed record UserDirectoryQuery
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public string? Search { get; init; }

    public Guid? TeamId { get; init; }
}
