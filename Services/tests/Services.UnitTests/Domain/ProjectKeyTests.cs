using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class ProjectKeyTests
{
    [Theory]
    [InlineData("web", "WEB")]
    [InlineData("  Api2 ", "API2")]
    [InlineData("ABCDEFGHIJ", "ABCDEFGHIJ")]
    public void Create_normalizes(string value, string expected)
    {
        Assert.Equal(expected, ProjectKey.Create(value).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("2WEB")]
    [InlineData("WEB-1")]
    [InlineData("AÑO")]
    [InlineData("ABCDEFGHIJK")]
    [InlineData("WEB\nX")]
    public void Create_rejects_invalid(string value)
    {
        Assert.Throws<ArgumentException>(() => ProjectKey.Create(value));
    }

    [Theory]
    [InlineData("Sitio web", "SW")]
    [InlineData("Marketing", "MAR")]
    [InlineData("Diseño de producto", "DDP")]
    [InlineData("Ñandú", "NAN")]
    [InlineData("Web 2.0", "W20")]
    [InlineData("2027 Plan anual", "PA")]
    [InlineData("3D", "PROY")]
    [InlineData("A b", "AB")]
    [InlineData("4 Ola", "OLA")]
    [InlineData("日本語", "PROY")]
    [InlineData("", "PROY")]
    [InlineData("uno dos tres cuatro cinco seis", "UDTCC")]
    public void Suggest_uses_initials_or_first_letters(string name, string expected)
    {
        var key = ProjectKey.Suggest(name).Value;

        Assert.Equal(expected, key);
        Assert.Equal(expected, ProjectKey.Create(key).Value);
    }

    [Fact]
    public void Suggest_skips_used_keys()
    {
        var used = new HashSet<string> { "DDP", "DDP2" };

        Assert.Equal("DDP3", ProjectKey.Suggest("Diseño de producto", used).Value);
    }

    [Theory]
    [InlineData("WEB-42", "WEB", 42)]
    [InlineData(" web-42 ", "WEB", 42)]
    [InlineData("DDP2-1", "DDP2", 1)]
    public void Identifier_is_parsed(string text, string key, int number)
    {
        Assert.Equal(new TaskIdentifier(key, number), TaskIdentifier.Parse(text));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("WEB")]
    [InlineData("WEB-")]
    [InlineData("WEB-0")]
    [InlineData("WEB-042")]
    [InlineData("WEB-42 login")]
    [InlineData("WEB-9999999999")]
    public void Other_text_is_not_an_identifier(string? text)
    {
        Assert.Null(TaskIdentifier.Parse(text));
    }

    [Fact]
    public void Task_loses_its_number_when_it_changes_project()
    {
        var task = TaskItem.Create(
            Guid.NewGuid(), TaskTitle.Create("T"), projectId: Guid.NewGuid());
        task.SetNumber(3);

        task.AssignToProject(task.ProjectId);
        Assert.Equal(3, task.Number);

        task.AssignToProject(null);
        Assert.Null(task.Number);
        Assert.Throws<InvalidOperationException>(() => task.SetNumber(1));
    }
}
