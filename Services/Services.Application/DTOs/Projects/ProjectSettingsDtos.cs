namespace Services.Application.DTOs.Projects;

public sealed record ProjectSettingsResponse(
    bool EnableBoard,
    bool EnableSprints,
    bool EnableComponents,
    bool EnableVersions);

public sealed record UpdateProjectSettingsRequest(
    bool EnableBoard,
    bool EnableSprints,
    bool EnableComponents,
    bool EnableVersions);
