using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class EmailTests
{
    [Fact]
    public void Create_normalizes_trim_and_lowercase()
    {
        var email = Email.Create("  Ana@Example.COM  ");

        Assert.Equal("ana@example.com", email.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_rejects_empty(string? value)
    {
        Assert.Throws<ArgumentException>(() => Email.Create(value!));
    }

    [Theory]
    [InlineData("no-arroba")]
    [InlineData("a@")]
    [InlineData("@b.com")]
    [InlineData("a b@c.com")]
    public void Create_rejects_invalid_format(string value)
    {
        Assert.Throws<ArgumentException>(() => Email.Create(value));
    }

    [Fact]
    public void Create_rejects_too_long()
    {
        var value = new string('a', 250) + "@b.com";
        Assert.Throws<ArgumentException>(() => Email.Create(value));
    }

    [Fact]
    public void Equality_is_by_value()
    {
        Assert.Equal(Email.Create("a@b.com"), Email.Create("a@b.com"));
    }
}
