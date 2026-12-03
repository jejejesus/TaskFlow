using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class SimpleValueObjectTests
{
    [Fact]
    public void ProjectName_trims_and_validates()
    {
        Assert.Equal("Mi proyecto", ProjectName.Create("  Mi proyecto ").Value);
        Assert.Throws<ArgumentException>(() => ProjectName.Create(""));
        Assert.Throws<ArgumentException>(() => ProjectName.Create(new string('a', ProjectName.MaxLength + 1)));
    }

    [Fact]
    public void TaskTitle_trims_and_validates()
    {
        Assert.Equal("Tarea", TaskTitle.Create("  Tarea ").Value);
        Assert.Throws<ArgumentException>(() => TaskTitle.Create(""));
        Assert.Throws<ArgumentException>(() => TaskTitle.Create(new string('a', TaskTitle.MaxLength + 1)));
    }

    [Fact]
    public void TaskDescription_trims_and_validates()
    {
        Assert.Equal("desc", TaskDescription.Create(" desc ").Value);
        Assert.Throws<ArgumentException>(() => TaskDescription.Create(new string('a', TaskDescription.MaxLength + 1)));
    }
}
