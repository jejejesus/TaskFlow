using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class ProjectManagementTests
{
    private static Project CreateProject()
        => Project.Create(
            Guid.NewGuid(),
            ProjectName.Create("Web"),
            key: ProjectKey.Create("WEB"),
            template: ProjectTemplate.Scrum);

    [Fact]
    public void Create_sets_project_management_defaults()
    {
        var project = CreateProject();

        Assert.Equal("WEB", project.Key.Value);
        Assert.Equal(ProjectStatus.Active, project.Status);
        Assert.Equal(ProjectTemplate.Scrum, project.Template);
        Assert.Equal(1, project.NextIssueNumber);
        Assert.NotNull(project.Settings);
        Assert.True(project.Settings!.EnableSprints);
    }

    [Fact]
    public void ReserveIssueNumber_increments_sequence()
    {
        var project = CreateProject();

        Assert.Equal(1, project.ReserveIssueNumber());
        Assert.Equal(2, project.ReserveIssueNumber());
        Assert.Equal(3, project.NextIssueNumber);
    }

    [Fact]
    public void ChangeStatus_updates_status_and_rejects_deleted()
    {
        var project = CreateProject();

        project.ChangeStatus(ProjectStatus.Archived);
        Assert.Equal(ProjectStatus.Archived, project.Status);

        Assert.Throws<InvalidOperationException>(
            () => project.ChangeStatus(ProjectStatus.Deleted));
    }

    [Fact]
    public void MarkDeleted_sets_deleted_status()
    {
        var project = CreateProject();

        project.MarkDeleted();

        Assert.Equal(ProjectStatus.Deleted, project.Status);
    }

    [Fact]
    public void AssignLead_sets_lead()
    {
        var project = CreateProject();
        var leadId = Guid.NewGuid();

        project.AssignLead(leadId);

        Assert.Equal(leadId, project.LeadUserId);
    }

    [Fact]
    public void CreateForTemplate_configures_features()
    {
        var kanban = ProjectSettings.CreateForTemplate(
            Guid.NewGuid(),
            ProjectTemplate.Kanban);
        var scrum = ProjectSettings.CreateForTemplate(
            Guid.NewGuid(),
            ProjectTemplate.Scrum);
        var simple = ProjectSettings.CreateForTemplate(
            Guid.NewGuid(),
            ProjectTemplate.SimpleTaskManagement);

        Assert.True(kanban.EnableBoard);
        Assert.False(kanban.EnableSprints);
        Assert.True(scrum.EnableSprints);
        Assert.False(simple.EnableBoard);
        Assert.False(simple.EnableComponents);
        Assert.False(simple.EnableVersions);
    }

    [Fact]
    public void ProjectComponent_validates_and_updates()
    {
        var projectId = Guid.NewGuid();
        var component = ProjectComponent.Create(
            projectId,
            "  API  ",
            "  descripción  ");

        Assert.Equal("API", component.Name);
        Assert.Equal("descripción", component.Description);

        component.UpdateDetails("Frontend", null, null);

        Assert.Equal("Frontend", component.Name);
        Assert.Null(component.Description);

        Assert.Throws<ArgumentException>(
            () => ProjectComponent.Create(projectId, " "));
    }

    [Fact]
    public void ProjectVersion_lifecycle()
    {
        var version = ProjectVersion.Create(
            Guid.NewGuid(),
            "1.0.0");

        Assert.Equal(ProjectVersionStatus.Unreleased, version.Status);

        version.Release();

        Assert.Equal(ProjectVersionStatus.Released, version.Status);
        Assert.NotNull(version.ReleaseDate);

        version.Archive();

        Assert.Equal(ProjectVersionStatus.Archived, version.Status);
    }

    [Fact]
    public void ProjectVersion_rejects_releasing_archived_version()
    {
        var version = ProjectVersion.Create(
            Guid.NewGuid(),
            "1.0.0");

        version.Archive();

        Assert.Throws<InvalidOperationException>(
            () => version.Release());
    }

    [Fact]
    public void ProjectVersion_validates_name()
    {
        Assert.Throws<ArgumentException>(
            () => ProjectVersion.Create(Guid.NewGuid(), " "));
        Assert.Throws<ArgumentException>(
            () => ProjectVersion.Create(Guid.Empty, "1.0.0"));
    }
}
