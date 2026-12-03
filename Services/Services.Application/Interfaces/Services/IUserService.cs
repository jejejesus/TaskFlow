using Services.Application.DTOs.Users;

namespace Services.Application.Interfaces.Services;

public interface IUserService
{
    Task<UserResponse?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UserResponse> UpdateAsync(
        Guid userId,
        Guid currentUserId,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default);

    Task<UserResponse> PatchAsync(
        Guid userId,
        Guid currentUserId,
        PatchUserRequest request,
        CancellationToken cancellationToken = default);
}
