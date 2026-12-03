using Services.Infrastructure.Security;

namespace Services.UnitTests.Infrastructure;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _sut = new();

    [Fact]
    public void Hash_produces_verifiable_hash()
    {
        var hash = _sut.Hash("S3cret!pass");

        Assert.StartsWith("pbkdf2-sha256$", hash);
        Assert.True(_sut.Verify(hash, "S3cret!pass"));
    }

    [Fact]
    public void Hash_uses_random_salt()
    {
        var h1 = _sut.Hash("S3cret!pass");
        var h2 = _sut.Hash("S3cret!pass");

        Assert.NotEqual(h1, h2);
        Assert.True(_sut.Verify(h1, "S3cret!pass"));
        Assert.True(_sut.Verify(h2, "S3cret!pass"));
    }

    [Fact]
    public void Verify_rejects_wrong_password()
    {
        var hash = _sut.Hash("S3cret!pass");

        Assert.False(_sut.Verify(hash, "S3cret!pasx"));
        Assert.False(_sut.Verify(hash, "S3cret!pass "));
        Assert.False(_sut.Verify(hash, ""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-hash")]
    [InlineData("pbkdf2-sha256$abc$x$y")]
    [InlineData("pbkdf2-sha256$100000$!!!$!!!")]
    [InlineData("otro$100000$c2FsdA==$aGFzaA==")]
    public void Verify_rejects_malformed_hash(string hashed)
    {
        Assert.False(_sut.Verify(hashed, "S3cret!pass"));
    }

    [Fact]
    public void Hash_rejects_empty_password()
    {
        Assert.ThrowsAny<ArgumentException>(() => _sut.Hash(""));
    }
}
