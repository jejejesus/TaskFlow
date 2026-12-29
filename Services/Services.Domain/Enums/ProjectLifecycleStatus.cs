namespace Services.Domain.Enums;

/// <summary>Etapa de un proyecto. No es lo mismo que los estatus de sus tareas.</summary>
public enum ProjectLifecycleStatus
{
    Active = 1,

    /// <summary>Se guarda sin terminar, o ya no interesa verlo.</summary>
    Archived = 2,

    /// <summary>El trabajo terminó.</summary>
    Closed = 3
}
