using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.UnitTests.Domain;

public class UserTests
{
    private static User CreateUser(string email = "ana@example.com")
        => User.Create(Email.Create(email), "hash", UserFullName.Create("Ana", "García"));

    [Fact]
    public void Create_sets_defaults()
    {
        var user = CreateUser();

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("ana@example.com", user.Email.Value);
        Assert.Equal("hash", user.PasswordHash);
        Assert.Equal("Ana García", user.FullName?.FullName);
        Assert.Equal("Ana", user.Name);
        Assert.Equal("García", user.FirstSurname);
        Assert.Null(user.PhoneNumber);
        Assert.Null(user.ProfilePhotoUrl);
        Assert.Equal(0, user.AccessFailedCount);
        Assert.Null(user.LockoutEnd);
        Assert.False(user.IsLockedOut(DateTimeOffset.UtcNow));
        Assert.True(user.CreatedAt <= DateTimeOffset.UtcNow);
        Assert.Equal(user.CreatedAt, user.UpdatedAt);
    }

    [Fact]
    public void Create_rejects_empty_password_hash()
    {
        Assert.Throws<ArgumentException>(() => User.Create(Email.Create("a@b.com"), ""));
        Assert.Throws<ArgumentException>(() => User.Create(Email.Create("a@b.com"), "   "));
    }

    [Fact]
    public void ChangeEmail_updates_and_touches()
    {
        var user = CreateUser();
        var before = user.UpdatedAt;

        user.ChangeEmail(Email.Create("nuevo@example.com"));

        Assert.Equal("nuevo@example.com", user.Email.Value);
        Assert.True(user.UpdatedAt >= before);
    }

    [Fact]
    public void ChangeEmail_rejects_null()
    {
        var user = CreateUser();

        Assert.Throws<ArgumentNullException>(() => user.ChangeEmail(null!));
    }

    [Fact]
    public void ChangePhoneNumber_sets_and_clears()
    {
        var user = CreateUser();

        user.ChangePhoneNumber(PhoneNumber.Create("+34 600 123 456"));
        Assert.Equal("+34600123456", user.PhoneNumber?.Value);

        user.ChangePhoneNumber(null);
        Assert.Null(user.PhoneNumber);
    }

    [Fact]
    public void ChangeProfilePhoto_sets_and_clears()
    {
        var user = CreateUser();

        user.ChangeProfilePhoto(ProfilePhotoUrl.Create("https://x.com/a.png"));
        Assert.Equal("https://x.com/a.png", user.ProfilePhotoUrl?.Value);

        user.ChangeProfilePhoto(null);
        Assert.Null(user.ProfilePhotoUrl);
    }

    [Fact]
    public void ChangeFullName_sets_and_clears()
    {
        var user = CreateUser();

        user.ChangeFullName(UserFullName.Create("Beto", "Ruiz", "Soto"));
        Assert.Equal("Beto Ruiz Soto", user.FullName?.FullName);

        user.ChangeFullName(null);
        Assert.Null(user.FullName);
        Assert.Null(user.Name);
    }

    [Fact]
    public void ChangePasswordHash_updates_and_rejects_empty()
    {
        var user = CreateUser();

        user.ChangePasswordHash("nuevo-hash");
        Assert.Equal("nuevo-hash", user.PasswordHash);

        Assert.Throws<ArgumentException>(() => user.ChangePasswordHash(""));
        Assert.Throws<ArgumentException>(() => user.ChangePasswordHash("   "));
    }

    [Fact]
    public void RegisterFailedAccess_increments_and_locks_after_threshold()
    {
        var user = CreateUser();
        var now = DateTimeOffset.UtcNow;

        for (var i = 1; i < User.MaxFailedAccessAttempts; i++)
        {
            user.RegisterFailedAccess(now);
            Assert.Equal(i, user.AccessFailedCount);
            Assert.False(user.IsLockedOut(now));
        }

        user.RegisterFailedAccess(now);

        Assert.Equal(0, user.AccessFailedCount); // reinicia al bloquear
        Assert.True(user.IsLockedOut(now));
        Assert.True(user.IsLockedOut(now.AddMinutes(1)));
        Assert.False(user.IsLockedOut(now.Add(User.LockoutDuration).AddSeconds(1)));
    }

    [Fact]
    public void ResetAccessFailures_clears_lockout()
    {
        var user = CreateUser();
        var now = DateTimeOffset.UtcNow;

        for (var i = 0; i < User.MaxFailedAccessAttempts; i++)
        {
            user.RegisterFailedAccess(now);
        }

        user.ResetAccessFailures();

        Assert.Equal(0, user.AccessFailedCount);
        Assert.Null(user.LockoutEnd);
        Assert.False(user.IsLockedOut(now));
    }
}
