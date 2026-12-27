using Services.Application.DTOs.Users;

namespace Services.Application.Interfaces.Services;

public interface IProfilePhotoService
{
    Task<UserResponse> UploadAsync(
        Guid userId,
        byte[] content,
        CancellationToken cancellationToken = default);

    Task<UserResponse> RemoveAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
