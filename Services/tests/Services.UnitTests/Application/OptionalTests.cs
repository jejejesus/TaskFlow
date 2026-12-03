using System.Text.Json;
using Services.Application.DTOs;
using Services.Application.DTOs.Users;

namespace Services.UnitTests.Application;

public class OptionalTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Default_is_none()
    {
        Optional<string> optional = default;

        Assert.False(optional.HasValue);
    }

    [Fact]
    public void Some_wraps_value()
    {
        var optional = Optional<int>.Some(5);

        Assert.True(optional.HasValue);
        Assert.Equal(5, optional.Value);
    }

    [Fact]
    public void GetValueOrDefault_returns_fallback_when_none()
    {
        Optional<string> none = default;

        Assert.Equal("x", none.GetValueOrDefault("x"));
        Assert.Equal("y", Optional<string>.Some("y").GetValueOrDefault("x"));
    }

    [Fact]
    public void Patch_absent_field_is_not_set()
    {
        var patch = JsonSerializer.Deserialize<PatchUserRequest>("{}", Json)!;

        Assert.False(patch.Email.HasValue);
        Assert.False(patch.PhoneNumber.HasValue);
        Assert.False(patch.ProfilePhotoUrl.HasValue);
        Assert.False(patch.Name.HasValue);
        Assert.False(patch.NewPassword.HasValue);
    }

    [Fact]
    public void Patch_explicit_null_is_set_to_null()
    {
        var patch = JsonSerializer.Deserialize<PatchUserRequest>(
            "{\"phoneNumber\":null,\"profilePhotoUrl\":null,\"secondSurname\":null}", Json)!;

        Assert.True(patch.PhoneNumber.HasValue);
        Assert.Null(patch.PhoneNumber.Value);
        Assert.True(patch.ProfilePhotoUrl.HasValue);
        Assert.Null(patch.ProfilePhotoUrl.Value);
        Assert.True(patch.SecondSurname.HasValue);
        Assert.Null(patch.SecondSurname.Value);
    }

    [Fact]
    public void Patch_value_is_set()
    {
        var patch = JsonSerializer.Deserialize<PatchUserRequest>(
            "{\"email\":\"a@b.com\",\"phoneNumber\":\"+34600123456\"}", Json)!;

        Assert.True(patch.Email.HasValue);
        Assert.Equal("a@b.com", patch.Email.Value);
        Assert.True(patch.PhoneNumber.HasValue);
        Assert.Equal("+34600123456", patch.PhoneNumber.Value);
    }

    [Fact]
    public void Patch_unknown_fields_are_ignored()
    {
        var patch = JsonSerializer.Deserialize<PatchUserRequest>("{\"nope\":1}", Json)!;

        Assert.False(patch.Email.HasValue);
    }
}
