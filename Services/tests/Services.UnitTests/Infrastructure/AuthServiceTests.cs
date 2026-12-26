using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using Services.Application.DTOs.Auth;
using Services.Infrastructure.Identity;
using Services.Infrastructure.Security;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Infrastructure;

public class AuthServiceTests
{
    private readonly FakeUserRepository _repository = new();
    private readonly Pbkdf2PasswordHasher _hasher = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "TaskFlow.Api",
            Audience = "TaskFlow.Client",
            SecretKey = Convert.ToBase64String(new byte[32]),
            ExpirationMinutes = 10080
        });

        _sut = new AuthService(_repository, _hasher, new JwtTokenGenerator(jwtOptions));
    }

    // ------------------------------------------------------------------
    // Register
    // ------------------------------------------------------------------
    [Fact]
    public async Task RegisterAsync_creates_user_and_returns_token()
    {
        var response = await _sut.RegisterAsync(CreateRequest("ana@example.com", "S3cret!pass"));

        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));
        Assert.True(response.ExpiresAt > DateTimeOffset.UtcNow);

        var user = Assert.Single(_repository.Users);
        Assert.Equal("ana@example.com", user.Email.Value);
        Assert.True(_hasher.Verify(user.PasswordHash, "S3cret!pass"));
        Assert.DoesNotContain("S3cret!pass", user.PasswordHash); // nunca se guarda en claro
    }

    [Fact]
    public async Task RegisterAsync_normalizes_email()
    {
        await _sut.RegisterAsync(CreateRequest("  Ana@Example.COM ", "S3cret!pass"));

        Assert.Equal("ana@example.com", _repository.Users.Single().Email.Value);
    }

    [Fact]
    public async Task RegisterAsync_accepts_optional_profile_fields()
    {
        var response = await _sut.RegisterAsync(new RegisterRequest(
            "ana@example.com", "S3cret!pass",
            Name: "Ana", FirstSurname: "García", SecondSurname: "López",
            PhoneNumber: "+34 600 123 456",
            ProfilePhotoUrl: "https://x.com/a.png"));

        var user = _repository.Users.Single();
        Assert.Equal("Ana García López", user.FullName?.FullName);
        Assert.Equal("+34600123456", user.PhoneNumber?.Value);
        Assert.Equal("https://x.com/a.png", user.ProfilePhotoUrl?.Value);
    }

    [Theory]
    [InlineData("", "S3cret!pass")]
    [InlineData("no-es-correo", "S3cret!pass")]
    [InlineData("ana@example.com", "")]
    [InlineData("ana@example.com", "weak")]
    public async Task RegisterAsync_rejects_invalid_input(string email, string password)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.RegisterAsync(CreateRequest(email, password)));
    }

    [Fact]
    public async Task RegisterAsync_rejects_duplicate_email()
    {
        await _sut.RegisterAsync(CreateRequest("ana@example.com", "S3cret!pass"));

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.RegisterAsync(CreateRequest("ana@example.com", "S3cret!pass")));
    }

    // ------------------------------------------------------------------
    // Login
    // ------------------------------------------------------------------
    [Fact]
    public async Task LoginAsync_returns_token_for_valid_credentials()
    {
        await _sut.RegisterAsync(CreateRequest("ana@example.com", "S3cret!pass"));

        var response = await _sut.LoginAsync(new LoginRequest("ana@example.com", "S3cret!pass"));

        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));
    }

    [Fact]
    public async Task LoginAsync_rejects_wrong_password()
    {
        await _sut.RegisterAsync(CreateRequest("ana@example.com", "S3cret!pass"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.LoginAsync(new LoginRequest("ana@example.com", "S3cret!pasx")));
    }

    [Fact]
    public async Task LoginAsync_rejects_unknown_email()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.LoginAsync(new LoginRequest("nadie@example.com", "S3cret!pass")));
    }

    [Fact]
    public async Task LoginAsync_locks_account_after_too_many_failures()
    {
        await _sut.RegisterAsync(CreateRequest("ana@example.com", "S3cret!pass"));

        for (var i = 0; i < Services.Domain.Entities.User.MaxFailedAccessAttempts; i++)
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => _sut.LoginAsync(new LoginRequest("ana@example.com", "wrong!pass")));
        }

        // Tras bloquear, incluso la contraseña correcta falla.
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.LoginAsync(new LoginRequest("ana@example.com", "S3cret!pass")));
    }

    // ------------------------------------------------------------------
    // Logout
    // ------------------------------------------------------------------
    [Fact]
    public async Task LogoutAsync_completes()
    {
        await _sut.LogoutAsync();
    }

    private static RegisterRequest CreateRequest(string email, string password)
    {
        return new RegisterRequest(email, password, Name: "Ana", FirstSurname: "García");
    }
}
