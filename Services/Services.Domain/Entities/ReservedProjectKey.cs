using Services.Domain.ValueObjects;

namespace Services.Domain.Entities;

/// <summary>
/// Clave actual o anterior de un proyecto. Las anteriores siguen reservadas, para que sus
/// identificadores nunca lleven a tareas de otro proyecto.
/// </summary>
public sealed class ReservedProjectKey
{
    /// <summary>Equipo o, en un proyecto personal, su dueño.</summary>
    public Guid SpaceId { get; private set; }

    public string Key { get; private set; } = null!;

    public Guid ProjectId { get; private set; }

    private ReservedProjectKey()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    public ReservedProjectKey(Guid spaceId, ProjectKey key, Guid projectId)
    {
        SpaceId = spaceId;
        Key = key.Value;
        ProjectId = projectId;
    }
}
