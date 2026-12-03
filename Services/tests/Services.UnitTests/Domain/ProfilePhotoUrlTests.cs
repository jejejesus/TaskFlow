using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class ProfilePhotoUrlTests
{
    [Theory]
    [InlineData("https://cdn.example.com/a.png")]
    [InlineData("http://localhost:5020/uploads/a.png")]
    [InlineData("/uploads/a.png")]
    public void Create_accepts_http_https_and_relative(string value)
    {
        var photo = ProfilePhotoUrl.Create(value);

        Assert.Equal(value, photo.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://x.com/a.png")]
    [InlineData("not a url")]
    [InlineData("/a/../b.png")]
    public void Create_rejects_invalid(string? value)
    {
        Assert.Throws<ArgumentException>(() => ProfilePhotoUrl.Create(value!));
    }
}
