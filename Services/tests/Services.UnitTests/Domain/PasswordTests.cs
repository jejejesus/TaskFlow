using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class PasswordTests
{
    [Fact]
    public void Create_accepts_strong_password()
    {
        var password = Password.Create("S3cret!pass");

        Assert.Equal("S3cret!pass", password.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_rejects_empty(string? value)
    {
        Assert.Throws<ArgumentException>(() => Password.Create(value!));
    }

    [Fact]
    public void Create_rejects_too_short()
    {
        Assert.Throws<ArgumentException>(() => Password.Create("Aa1!aaa")); // 7
    }

    [Fact]
    public void Create_rejects_too_long()
    {
        Assert.Throws<ArgumentException>(() => Password.Create("Aa1!" + new string('a', 130)));
    }

    [Theory]
    [InlineData("s3cret!pass")] // sin mayúscula
    [InlineData("S3CRET!PASS")] // sin minúscula
    [InlineData("Secret!pass")] // sin dígito
    [InlineData("S3cretPass")]  // sin no alfanumérico
    public void Create_enforces_policy(string value)
    {
        Assert.Throws<ArgumentException>(() => Password.Create(value));
    }

    [Fact]
    public void ToString_does_not_leak_value()
    {
        var password = Password.Create("S3cret!pass");

        Assert.DoesNotContain("S3cret!pass", password.ToString());
    }
}
