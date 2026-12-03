using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class UserFullNameTests
{
    [Fact]
    public void Create_builds_full_name_without_second_surname()
    {
        var name = UserFullName.Create("Ana", "García");

        Assert.Equal("Ana", name.Name);
        Assert.Equal("García", name.FirstSurname);
        Assert.Null(name.SecondSurname);
        Assert.Equal("Ana García", name.FullName);
        Assert.Equal("Ana García", name.ToString());
    }

    [Fact]
    public void Create_builds_full_name_with_second_surname()
    {
        var name = UserFullName.Create("Ana", "García", "López");

        Assert.Equal("Ana García López", name.FullName);
    }

    [Fact]
    public void Create_trims_components()
    {
        var name = UserFullName.Create("  Ana ", " García ", " López ");

        Assert.Equal("Ana", name.Name);
        Assert.Equal("García", name.FirstSurname);
        Assert.Equal("López", name.SecondSurname);
    }

    [Theory]
    [InlineData("", "García")]
    [InlineData("   ", "García")]
    [InlineData("Ana", "")]
    [InlineData("Ana", "   ")]
    public void Create_requires_name_and_first_surname(string name, string firstSurname)
    {
        Assert.Throws<ArgumentException>(() => UserFullName.Create(name, firstSurname));
    }

    [Fact]
    public void Create_rejects_too_long_components()
    {
        Assert.Throws<ArgumentException>(() =>
            UserFullName.Create(new string('a', (int)(UserFullName.MaxLength * 1.5) + 1), "García"));

        Assert.Throws<ArgumentException>(() =>
            UserFullName.Create("Ana", new string('a', UserFullName.MaxLength + 1)));

        Assert.Throws<ArgumentException>(() =>
            UserFullName.Create("Ana", "García", new string('a', UserFullName.MaxLength + 1)));
    }
}
