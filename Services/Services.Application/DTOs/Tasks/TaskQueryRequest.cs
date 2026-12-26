using Services.Domain.Enums;

namespace Services.Application.DTOs.Tasks;

public sealed record TaskQueryRequest
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;

    /// <summary>Grupo del estatus.</summary>
    public TaskCurrentStatus? Status { get; init; }

    /// <summary>Estatus de un proyecto.</summary>
    public Guid? StatusId { get; init; }

    public TaskPriority? Priority { get; init; }

    /// <summary>Persona responsable. No se combina con <see cref="Unassigned"/>.</summary>
    public Guid? AssigneeId { get; init; }

    /// <summary>Solo las tareas sin responsables.</summary>
    public bool Unassigned { get; init; }

    /// <summary>Lista de un proyecto. No se combina con <see cref="WithoutList"/>.</summary>
    public Guid? ListId { get; init; }

    /// <summary>Solo las tareas sin lista.</summary>
    public bool WithoutList { get; init; }

    public string? Search { get; init; }

    public string SortBy { get; init; } = "createdAt";

    public string SortDirection { get; init; } = "desc";
}