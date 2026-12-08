using Services.Domain.Enums;

namespace Services.Domain.Entities;

public sealed class ProjectSettings
{
    public Guid ProjectId { get; private set; }

    public bool EnableBoard { get; private set; }

    public bool EnableSprints { get; private set; }

    public bool EnableComponents { get; private set; }

    public bool EnableVersions { get; private set; }

    public Project? Project { get; private set; }

    private ProjectSettings()
    {
        // Constructor utilizado por Entity Framework Core.
    }

    private ProjectSettings(
        Guid projectId,
        bool enableBoard,
        bool enableSprints,
        bool enableComponents,
        bool enableVersions)
    {
        if (projectId == Guid.Empty)
        {
            throw new ArgumentException(
                "El identificador del proyecto es obligatorio.",
                nameof(projectId));
        }

        ProjectId = projectId;
        EnableBoard = enableBoard;
        EnableSprints = enableSprints;
        EnableComponents = enableComponents;
        EnableVersions = enableVersions;
    }

    public static ProjectSettings CreateForTemplate(
        Guid projectId,
        ProjectTemplate template)
    {
        if (!Enum.IsDefined(template))
        {
            throw new ArgumentOutOfRangeException(
                nameof(template),
                "La plantilla del proyecto no es válida.");
        }

        return template switch
        {
            ProjectTemplate.Scrum => new ProjectSettings(
                projectId,
                enableBoard: true,
                enableSprints: true,
                enableComponents: true,
                enableVersions: true),

            ProjectTemplate.SimpleTaskManagement => new ProjectSettings(
                projectId,
                enableBoard: false,
                enableSprints: false,
                enableComponents: false,
                enableVersions: false),

            _ => new ProjectSettings(
                projectId,
                enableBoard: true,
                enableSprints: false,
                enableComponents: true,
                enableVersions: true)
        };
    }

    public void Update(
        bool enableBoard,
        bool enableSprints,
        bool enableComponents,
        bool enableVersions)
    {
        EnableBoard = enableBoard;
        EnableSprints = enableSprints;
        EnableComponents = enableComponents;
        EnableVersions = enableVersions;
    }
}
