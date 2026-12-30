namespace Services.Application.DTOs.Trash;

public sealed record TrashQuery
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public Guid? ProjectId { get; init; }

    /// <summary>Texto del título o un identificador completo.</summary>
    public string? Search { get; init; }
}
