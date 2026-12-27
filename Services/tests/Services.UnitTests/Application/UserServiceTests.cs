using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Users;
using Services.Application.Exceptions;
using Services.Application.Services;
using Services.Application.DTOs;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;
using Services.UnitTests.Fakes;

namespace Services.UnitTests.Application;

public class UserServiceTests
{
    private readonly FakeUserRepository _repository = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly UserService _sut;

    private readonly Guid _userId = Guid.NewGuid();

    public UserServiceTests()
    {
        _sut = new UserService(_repository, _hasher);
        _repository.Users.Add(CreateUserWithId(_userId, "ana@example.com", "S3cret!pass"));
    }

    private User CreateUserWithId(Guid id, string email, string password)
    {
        var user = User.Create(
            Email.Create(email),
            _hasher.Hash(password),
            UserFullName.Create("Ana", "García"));

        // El Id se asigna en User.Create; lo fijamos vía reflexión en el test.
        typeof(User).GetProperty(nameof(User.Id))!.SetValue(user, id);
        return user;
    }

    // ------------------------------------------------------------------
    // PUT
    // ------------------------------------------------------------------
    [Fact]
    public async Task Update_full_replaces_profile()
    {
        var request = new UpdateUserRequest
        {
            Name = "Ana",
            FirstSurname = "García",
            SecondSurname = "López",
            Email = "nuevo@example.com",
            PhoneNumber = Optional<string?>.Some("+34 600 123 456")
        };

        var response = await _sut.UpdateAsync(_userId, _userId, request);

        Assert.Equal("Ana García López", response.FullName);
        Assert.Equal("nuevo@example.com", response.Email);
        Assert.Equal("+34600123456", response.PhoneNumber);
        Assert.Equal(1, _repository.UpdateCount);
    }

    [Fact]
    public async Task Update_null_clears_optional_fields()
    {
        var user = _repository.Users.Single();
        user.ChangePhoneNumber(PhoneNumber.Create("+34600123456"));
        user.ChangeProfilePhoto(ProfilePhotoUrl.Create("https://x.com/a.png"));

        var request = new UpdateUserRequest
        {
            PhoneNumber = Optional<string?>.Some(null),
            ProfilePhotoUrl = Optional<string?>.Some(null)
        };

        var response = await _sut.UpdateAsync(_userId, _userId, request);

        Assert.Null(response.PhoneNumber);
        Assert.Null(response.ProfilePhotoUrl);
    }

    [Fact]
    public async Task Update_keeps_email_and_name_when_not_sent()
    {
        var response = await _sut.UpdateAsync(
            _userId, _userId, new UpdateUserRequest());

        Assert.Equal("ana@example.com", response.Email);
        Assert.Equal("Ana García", response.FullName);
    }

    [Fact]
    public async Task Update_changes_password_with_verified_current()
    {
        var request = new UpdateUserRequest
        {
            CurrentPassword = "S3cret!pass",
            NewPassword = "N3w!secret"
        };

        await _sut.UpdateAsync(_userId, _userId, request);

        var user = _repository.Users.Single();
        Assert.True(_hasher.Verify(user.PasswordHash, "N3w!secret"));
    }

    [Fact]
    public async Task Update_password_accepts_password_alias()
    {
        var request = new UpdateUserRequest
        {
            CurrentPassword = "S3cret!pass",
            Password = "N3w!secret"
        };

        await _sut.UpdateAsync(_userId, _userId, request);

        Assert.True(_hasher.Verify(_repository.Users.Single().PasswordHash, "N3w!secret"));
    }

    [Fact]
    public async Task Update_rejects_wrong_current_password()
    {
        var request = new UpdateUserRequest
        {
            CurrentPassword = "wrong",
            NewPassword = "N3w!secret"
        };

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.UpdateAsync(_userId, _userId, request));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_requires_current_password(string? currentPassword)
    {
        var request = new UpdateUserRequest
        {
            CurrentPassword = currentPassword,
            NewPassword = "N3w!secret"
        };

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.UpdateAsync(_userId, _userId, request));
        Assert.True(_hasher.Verify(_repository.Users.Single().PasswordHash, "S3cret!pass"));
    }

    [Fact]
    public async Task Update_rejects_weak_new_password()
    {
        var request = new UpdateUserRequest
        {
            CurrentPassword = "S3cret!pass",
            NewPassword = "weak"
        };

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.UpdateAsync(_userId, _userId, request));
    }

    [Fact]
    public async Task Update_rejects_duplicate_email()
    {
        _repository.Users.Add(CreateUserWithId(Guid.NewGuid(), "otro@example.com", "S3cret!pass"));

        var request = new UpdateUserRequest { Email = "otro@example.com" };

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.UpdateAsync(_userId, _userId, request));
    }

    [Fact]
    public async Task Update_rejects_invalid_email()
    {
        var request = new UpdateUserRequest { Email = "no-es-correo" };

        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.UpdateAsync(_userId, _userId, request));
    }

    [Fact]
    public async Task Update_forbidden_for_other_user()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.UpdateAsync(_userId, Guid.NewGuid(), new UpdateUserRequest()));
    }

    [Fact]
    public async Task Update_not_found()
    {
        var id = Guid.NewGuid();

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.UpdateAsync(id, id, new UpdateUserRequest()));
    }

    // ------------------------------------------------------------------
    // PATCH
    // ------------------------------------------------------------------
    [Fact]
    public async Task Patch_only_changes_sent_fields()
    {
        var user = _repository.Users.Single();
        user.ChangePhoneNumber(PhoneNumber.Create("+34600123456"));

        var response = await _sut.PatchAsync(_userId, _userId, new PatchUserRequest
        {
            Email = Optional<string>.Some("nuevo@example.com")
        });

        Assert.Equal("nuevo@example.com", response.Email);
        Assert.Equal("Ana García", response.FullName);       // sin cambios
        Assert.Equal("+34600123456", response.PhoneNumber);  // sin cambios
    }

    [Fact]
    public async Task Patch_clears_phone_with_explicit_null()
    {
        var user = _repository.Users.Single();
        user.ChangePhoneNumber(PhoneNumber.Create("+34600123456"));

        var response = await _sut.PatchAsync(_userId, _userId, new PatchUserRequest
        {
            PhoneNumber = Optional<string?>.Some(null)
        });

        Assert.Null(response.PhoneNumber);
    }

    [Fact]
    public async Task Patch_keeps_the_current_profile_photo()
    {
        _repository.Users.Single()
            .ChangeProfilePhoto(ProfilePhotoUrl.Create("https://x.com/a.png"));

        var response = await _sut.PatchAsync(_userId, _userId, new PatchUserRequest
        {
            ProfilePhotoUrl = Optional<string?>.Some("https://x.com/a.png")
        });

        Assert.Equal("https://x.com/a.png", response.ProfilePhotoUrl);
    }

    [Theory]
    [InlineData("https://x.com/b.png")]
    [InlineData("/media/9f5a4b1e-6f0c-4b51-9f3a-0d5a2f6f7c11")]
    public async Task Update_and_patch_reject_a_new_profile_photo(string photo)
    {
        var value = Optional<string?>.Some(photo);

        await Assert.ThrowsAsync<ValidationException>(() => _sut.UpdateAsync(
            _userId, _userId, new UpdateUserRequest { ProfilePhotoUrl = value }));
        await Assert.ThrowsAsync<ValidationException>(() => _sut.PatchAsync(
            _userId, _userId, new PatchUserRequest { ProfilePhotoUrl = value }));

        Assert.Null(_repository.Users.Single().ProfilePhotoUrl);
    }

    [Fact]
    public async Task Patch_partial_name_rebuilds_full_name_keeping_rest()
    {
        var response = await _sut.PatchAsync(_userId, _userId, new PatchUserRequest
        {
            FirstSurname = Optional<string>.Some("Ruiz")
        });

        Assert.Equal("Ana Ruiz", response.FullName);
        Assert.Equal("Ana", response.Name);
        Assert.Equal("Ruiz", response.FirstSurname);
    }

    [Fact]
    public async Task Patch_changes_password()
    {
        var response = await _sut.PatchAsync(_userId, _userId, new PatchUserRequest
        {
            CurrentPassword = Optional<string>.Some("S3cret!pass"),
            NewPassword = Optional<string>.Some("N3w!secret")
        });

        Assert.Equal("ana@example.com", response.Email);
        Assert.True(_hasher.Verify(_repository.Users.Single().PasswordHash, "N3w!secret"));
    }

    [Fact]
    public async Task Patch_rejects_wrong_current_password()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _sut.PatchAsync(_userId, _userId, new PatchUserRequest
            {
                CurrentPassword = Optional<string>.Some("wrong"),
                NewPassword = Optional<string>.Some("N3w!secret")
            }));
    }

    [Fact]
    public async Task Patch_requires_current_password()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.PatchAsync(_userId, _userId, new PatchUserRequest
            {
                NewPassword = Optional<string>.Some("N3w!secret")
            }));
        Assert.True(_hasher.Verify(_repository.Users.Single().PasswordHash, "S3cret!pass"));
    }

    [Fact]
    public async Task Patch_requires_current_password_with_password_alias()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.PatchAsync(_userId, _userId, new PatchUserRequest
            {
                Password = Optional<string>.Some("N3w!secret")
            }));
        Assert.True(_hasher.Verify(_repository.Users.Single().PasswordHash, "S3cret!pass"));
    }

    [Fact]
    public async Task Patch_forbidden_for_other_user()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _sut.PatchAsync(_userId, Guid.NewGuid(), new PatchUserRequest()));
    }

    [Fact]
    public async Task Patch_empty_request_does_not_change_anything()
    {
        var before = _repository.Users.Single();
        var beforeEmail = before.Email.Value;

        var response = await _sut.PatchAsync(_userId, _userId, new PatchUserRequest());

        Assert.Equal(beforeEmail, response.Email);
    }

    // ------------------------------------------------------------------
    // GET
    // ------------------------------------------------------------------
    [Fact]
    public async Task GetById_returns_null_when_missing()
    {
        var result = await _sut.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task GetById_never_exposes_password_hash()
    {
        var response = await _sut.GetByIdAsync(_userId);

        Assert.NotNull(response);
        Assert.DoesNotContain("hash", response!.Email);
        // El DTO no tiene ningún campo de hash de contraseña.
        Assert.DoesNotContain(
            typeof(UserResponse).GetProperties(),
            p => p.Name.Contains("Password", StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains("Hash", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Patch_saves_the_time_zone_and_keeps_it_when_missing()
    {
        await _sut.PatchAsync(_userId, _userId, new PatchUserRequest
        {
            TimeZone = Optional<string>.Some("America/Mexico_City")
        });
        var response = await _sut.PatchAsync(_userId, _userId, new PatchUserRequest());

        Assert.Equal("America/Mexico_City", response.TimeZone);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Zona/Inexistente")]
    [InlineData("../../etc/passwd")]
    public async Task Patch_rejects_an_invalid_time_zone(string? timeZone)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _sut.PatchAsync(
            _userId, _userId, new PatchUserRequest
            {
                TimeZone = Optional<string>.Some(timeZone!)
            }));
    }
}
