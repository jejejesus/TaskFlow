using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class ProjectKeyTests
{
    [Fact]
    public void Create_normalizes_to_uppercase()
    {
        var key = ProjectKey.Create(" task1 ");

        Assert.Equal("TASK1", key.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("1ABC")]
    [InlineData("ABC-DEF")]
    [InlineData("ABCDEFGHIJK")]
    public void Create_rejects_invalid_values(string value)
    {
        Assert.Throws<ArgumentException>(() => ProjectKey.Create(value));
    }

    [Fact]
    public void FromName_generates_a_valid_key()
    {
        var key = ProjectKey.FromName("Mi Proyecto Web");

        Assert.Equal("MIPROY", key.Value);
    }

    [Fact]
    public void FromName_prefixes_numeric_names()
    {
        var key = ProjectKey.FromName("123 Proyecto");

        Assert.StartsWith("P", key.Value);
    }

    [Fact]
    public void FromName_falls_back_for_empty_names()
    {
        var key = ProjectKey.FromName("!!!");

        Assert.Equal("PROJ", key.Value);
    }
}
