using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Users;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Security;
using Services.Domain.ValueObjects;

namespace Services.Application.Services;

public sealed class UserService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher
) : IUserService
{
    public async Task<UserResponse?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);

        var user = await userRepository.GetByIdAsync(userId, cancellationToken);

        return user is null ? null : MapToResponse(user);
    }

    // ------------------------------------------------------------------
    // PUT: reemplaza el perfil mutable completo.
    // ------------------------------------------------------------------
    public async Task<UserResponse> UpdateAsync(
        Guid userId,
        Guid currentUserId,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUserId(userId);
        ValidateUserId(currentUserId);
        EnsureSelf(currentUserId, userId);

        var user = await GetRequiredUserAsync(userId, cancellationToken);

        // email: si se envía, se valida y reemplaza; si no, se conserva.
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = CreateEmail(request.Email);
            await ChangeEmailIfNeededAsync(user, email, cancellationToken);
        }

        // Nombre: si se envían campos de nombre, se reconstruye; name+firstSurname juntos.
        var nameProvided =
            request.Name is not null ||
            request.FirstSurname is not null ||
            request.SecondSurname is not null;

        if (nameProvided)
        {
            var currentName = user.FullName;

            var name = request.Name ?? currentName?.Name;
            var firstSurname = request.FirstSurname ?? currentName?.FirstSurname;

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(firstSurname))
            {
                throw new ValidationException(
                    "Para modificar el nombre debes enviar name y firstSurname.");
            }

            var secondSurname = request.SecondSurname ?? currentName?.SecondSurname;

            user.ChangeFullName(CreateFullName(name, firstSurname, secondSurname));
        }

        // phoneNumber / profilePhotoUrl: si se envían, reemplazan; null => borrar; ausente => conservar.
        if (request.PhoneNumber.HasValue)
        {
            var phone = request.PhoneNumber.Value;

            user.ChangePhoneNumber(
                string.IsNullOrWhiteSpace(phone)
                    ? null
                    : CreatePhoneNumber(phone));
        }

        if (request.ProfilePhotoUrl.HasValue)
        {
            var photo = request.ProfilePhotoUrl.Value;

            user.ChangeProfilePhoto(
                string.IsNullOrWhiteSpace(photo)
                    ? null
                    : CreateProfilePhotoUrl(photo));
        }

        await ApplyPasswordChangeAsync(
            user,
            request.CurrentPassword,
            request.NewPassword ?? request.Password);

        await userRepository.UpdateAsync(user, cancellationToken);

        return MapToResponse(user);
    }

    // ------------------------------------------------------------------
    // PATCH: actualización parcial; los campos ausentes no cambian.
    // ------------------------------------------------------------------
    public async Task<UserResponse> PatchAsync(
        Guid userId,
        Guid currentUserId,
        PatchUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateUserId(userId);
        ValidateUserId(currentUserId);
        EnsureSelf(currentUserId, userId);

        var user = await GetRequiredUserAsync(userId, cancellationToken);

        // Nombre (parcial): se reconstruye el UserFullName con lo actual + lo enviado.
        if (request.Name.HasValue || request.FirstSurname.HasValue || request.SecondSurname.HasValue)
        {
            var currentName = user.FullName;

            var name = request.Name.HasValue ? request.Name.Value : currentName?.Name;
            var firstSurname = request.FirstSurname.HasValue
                ? request.FirstSurname.Value
                : currentName?.FirstSurname;

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(firstSurname))
            {
                throw new ValidationException(
                    "Para modificar el nombre debes enviar name y firstSurname.");
            }

            string? secondSurname;

            if (request.SecondSurname.HasValue)
            {
                secondSurname = request.SecondSurname.Value;
            }
            else
            {
                secondSurname = currentName?.SecondSurname;
            }

            user.ChangeFullName(CreateFullName(name, firstSurname, secondSurname));
        }

        if (request.Email.HasValue)
        {
            var email = CreateEmail(request.Email.Value);
            await ChangeEmailIfNeededAsync(user, email, cancellationToken);
        }

        if (request.PhoneNumber.HasValue)
        {
            var phone = request.PhoneNumber.Value;

            user.ChangePhoneNumber(
                string.IsNullOrWhiteSpace(phone)
                    ? null
                    : CreatePhoneNumber(phone));
        }

        if (request.ProfilePhotoUrl.HasValue)
        {
            var photo = request.ProfilePhotoUrl.Value;

            user.ChangeProfilePhoto(
                string.IsNullOrWhiteSpace(photo)
                    ? null
                    : CreateProfilePhotoUrl(photo));
        }

        var newPassword = request.NewPassword.HasValue
            ? request.NewPassword.Value
            : (request.Password.HasValue ? request.Password.Value : null);

        await ApplyPasswordChangeAsync(
            user,
            request.CurrentPassword.HasValue ? request.CurrentPassword.Value : null,
            newPassword);

        await userRepository.UpdateAsync(user, cancellationToken);

        return MapToResponse(user);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------
    private Task ApplyPasswordChangeAsync(
        User user,
        string? currentPassword,
        string? newPassword)
    {
        if (newPassword is null)
        {
            return Task.CompletedTask;
        }

        if (string.IsNullOrWhiteSpace(newPassword))
        {
            throw new ValidationException("La nueva contraseña es obligatoria.");
        }

        // currentPassword es opcional; si se envía, se verifica contra el hash actual.
        if (!string.IsNullOrWhiteSpace(currentPassword)
            && !passwordHasher.Verify(user.PasswordHash, currentPassword))
        {
            throw new UnauthorizedAccessException(
                "La contraseña actual es incorrecta.");
        }

        Password validatedPassword;

        try
        {
            validatedPassword = Password.Create(newPassword);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }

        user.ChangePasswordHash(passwordHasher.Hash(validatedPassword.Value));

        return Task.CompletedTask;
    }

    private async Task ChangeEmailIfNeededAsync(
        User user,
        Email email,
        CancellationToken cancellationToken)
    {
        if (user.Email == email)
        {
            return;
        }

        if (await userRepository.ExistsByEmailAsync(email, user.Id, cancellationToken))
        {
            throw new ValidationException(
                "Ya existe una cuenta con ese correo electrónico.");
        }

        user.ChangeEmail(email);
    }

    private async Task<User> GetRequiredUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken);

        if (user is null)
        {
            throw new NotFoundException("El usuario no existe.");
        }

        return user;
    }

    private static void EnsureSelf(Guid currentUserId, Guid userId)
    {
        if (currentUserId != userId)
        {
            throw new ForbiddenException(
                "No puedes modificar otro usuario.");
        }
    }

    private static Email CreateEmail(string? value)
    {
        try
        {
            return Email.Create(value ?? string.Empty);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }
    }

    private static UserFullName CreateFullName(
        string name,
        string firstSurname,
        string? secondSurname)
    {
        try
        {
            return UserFullName.Create(name, firstSurname, secondSurname);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }
    }

    private static PhoneNumber CreatePhoneNumber(string value)
    {
        try
        {
            return PhoneNumber.Create(value);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }
    }

    private static ProfilePhotoUrl CreateProfilePhotoUrl(string value)
    {
        try
        {
            return ProfilePhotoUrl.Create(value);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException("El identificador del usuario es obligatorio.");
        }
    }

    private static UserResponse MapToResponse(User user)
    {
        return new UserResponse(
            Id: user.Id,
            Name: user.FullName?.Name,
            FirstSurname: user.FullName?.FirstSurname,
            SecondSurname: user.FullName?.SecondSurname,
            FullName: user.FullName?.FullName,
            Email: user.Email.Value,
            PhoneNumber: user.PhoneNumber?.Value,
            ProfilePhotoUrl: user.ProfilePhotoUrl?.Value,
            CreatedAt: user.CreatedAt,
            UpdatedAt: user.UpdatedAt);
    }
}
