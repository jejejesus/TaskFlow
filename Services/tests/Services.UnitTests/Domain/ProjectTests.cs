using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class ProjectTests
{
    [Fact]
    public void Create_sets_defaults()
    {
        var userId = Guid.NewGuid();
        var project = Project.Create(userId, ProjectName.Create("Web"), "desc");

        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.Equal(userId, project.UserId);
        Assert.Equal("Web", project.Name.Value);
        Assert.Equal("desc", project.Description);
        Assert.Equal("#6366F1", project.Color);
        Assert.Empty(project.Tasks);
    }

    [Fact]
    public void Create_rejects_empty_user_id()
    {
        Assert.Throws<ArgumentException>(() => Project.Create(Guid.Empty, ProjectName.Create("Web")));
    }

    [Fact]
    public void Create_rejects_invalid_color()
    {
        Assert.Throws<ArgumentException>(() => Project.Create(Guid.NewGuid(), ProjectName.Create("Web"), color: "rojo"));
        Assert.Throws<ArgumentException>(() => Project.Create(Guid.NewGuid(), ProjectName.Create("Web"), color: "#12345"));
    }

    [Fact]
    public void Color_is_normalized_to_uppercase()
    {
        var project = Project.Create(Guid.NewGuid(), ProjectName.Create("Web"), color: "#a1b2c3");

        Assert.Equal("#A1B2C3", project.Color);
    }

    [Fact]
    public void UpdateDetails_replaces_values()
    {
        var project = Project.Create(Guid.NewGuid(), ProjectName.Create("Web"));

        project.UpdateDetails(ProjectName.Create("Api"), "nueva", "#112233");

        Assert.Equal("Api", project.Name.Value);
        Assert.Equal("nueva", project.Description);
        Assert.Equal("#112233", project.Color);
    }

    [Fact]
    public void Description_is_trimmed_and_blank_becomes_null()
    {
        var project = Project.Create(Guid.NewGuid(), ProjectName.Create("Web"), "  hola  ");
        Assert.Equal("hola", project.Description);

        project.UpdateDetails(ProjectName.Create("Web"), "   ", "#112233");
        Assert.Null(project.Description);
    }
}
