using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Users;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.Application.Services;

public sealed class ProfilePhotoService(
    IUserRepository userRepository,
    IStoredFileRepository fileRepository,
    IFileStorage storage,
    IImageProcessor imageProcessor
) : IProfilePhotoService
{
    public const int MaxUploadBytes = 5 * 1024 * 1024;

    public async Task<UserResponse> UploadAsync(
        Guid userId,
        byte[] content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.Length == 0)
        {
            throw new ValidationException("Elige una imagen.");
        }

        if (content.Length > MaxUploadBytes)
        {
            throw new ValidationException("La foto no puede superar los 5 MB.");
        }

        var user = await GetRequiredUserAsync(userId, cancellationToken);

        var image = await imageProcessor.CreateProfilePhotoAsync(
            content,
            cancellationToken);

        var file = StoredFile.CreateProfilePhoto(
            userId,
            image.ContentType,
            image.Content.Length,
            DateTimeOffset.UtcNow);

        // Los datos se guardan antes que el contenido, para que ningún archivo
        // quede en el almacenamiento sin que TaskFlow lo sepa.
        await fileRepository.AddAsync(file, cancellationToken);
        await storage.SaveAsync(
            file.Key,
            image.Content,
            file.ContentType,
            cancellationToken);

        await ChangePhotoAsync(
            user,
            ProfilePhotoUrl.ForStoredFile(file.Id),
            cancellationToken);

        return UserService.MapToResponse(user);
    }

    public async Task<UserResponse> RemoveAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetRequiredUserAsync(userId, cancellationToken);

        if (user.ProfilePhotoUrl is not null)
        {
            await ChangePhotoAsync(user, null, cancellationToken);
        }

        return UserService.MapToResponse(user);
    }

    private async Task ChangePhotoAsync(
        User user,
        ProfilePhotoUrl? photo,
        CancellationToken cancellationToken)
    {
        var previousFileId = user.ProfilePhotoUrl?.StoredFileId;

        user.ChangeProfilePhoto(photo);
        await userRepository.UpdateAsync(user, cancellationToken);

        if (previousFileId is null)
        {
            return;
        }

        // El cambio ya se guardó, así que termina aunque se cancele la petición.
        var previous = await fileRepository.GetByIdAsync(
            previousFileId.Value,
            CancellationToken.None);

        if (previous is null)
        {
            return;
        }

        try
        {
            await storage.DeleteAsync(previous.Key, CancellationToken.None);
            await fileRepository.DeleteAsync(previous.Id, CancellationToken.None);
        }
        catch (StorageUnavailableException)
        {
            // La foto anterior se elimina en la próxima limpieza.
        }
    }

    private async Task<User> GetRequiredUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("El usuario no existe.");
    }
}
