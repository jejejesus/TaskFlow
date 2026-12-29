namespace Services.Application.DTOs.Links;

/// <summary>Un vínculo, visto desde una de sus dos tareas.</summary>
public enum TaskLinkType
{
    RelatedTo = 1,

    /// <summary>Esta tarea repite a la otra, que es la original.</summary>
    DuplicateOf = 2,

    /// <summary>La otra tarea repite a esta.</summary>
    DuplicatedBy = 3
}
