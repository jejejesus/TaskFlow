using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs.Auth;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Security;
using Services.Domain.ValueObjects;

namespace Services.Infrastructure.Identity;

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    JwtTokenGenerator tokenGenerator) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // email obligatorio y válido.
        Email email;

        try
        {
            email = Email.Create(request.Email ?? string.Empty);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }

        // contraseña obligatoria y que cumple la política.
        Password password;

        try
        {
            password = Password.Create(request.Password ?? string.Empty);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationException(exception.Message);
        }

        if (await userRepository.ExistsByEmailAsync(email, cancellationToken: cancellationToken))
        {
            throw new ValidationException(
                "Ya existe una cuenta con ese correo electrónico.");
        }

        // Nombre completo opcional (name + firstSurname; secondSurname opcional).
        UserFullName? fullName = null;

        if (!string.IsNullOrWhiteSpace(request.Name)
            || !string.IsNullOrWhiteSpace(request.FirstSurname)
            || !string.IsNullOrWhiteSpace(request.SecondSurname))
        {
            if (string.IsNullOrWhiteSpace(request.Name)
                || string.IsNullOrWhiteSpace(request.FirstSurname))
            {
                throw new ValidationException(
                    "Para registrar un nombre debes enviar name y firstSurname.");
            }

            try
            {
                fullName = UserFullName.Create(
                    request.Name,
                    request.FirstSurname,
                    request.SecondSurname);
            }
            catch (ArgumentException exception)
            {
                throw new ValidationException(exception.Message);
            }
        }

        PhoneNumber? phoneNumber = null;

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            try
            {
                phoneNumber = PhoneNumber.Create(request.PhoneNumber);
            }
            catch (ArgumentException exception)
            {
                throw new ValidationException(exception.Message);
            }
        }

        ProfilePhotoUrl? profilePhotoUrl = null;

        if (!string.IsNullOrWhiteSpace(request.ProfilePhotoUrl))
        {
            try
            {
                profilePhotoUrl = ProfilePhotoUrl.Create(request.ProfilePhotoUrl);
            }
            catch (ArgumentException exception)
            {
                throw new ValidationException(exception.Message);
            }
        }

        var user = User.Create(
            email,
            passwordHasher.Hash(password.Value),
            fullName,
            phoneNumber,
            profilePhotoUrl);

        await userRepository.AddAsync(user, cancellationToken);

        return tokenGenerator.Generate(user.Id, user.Email.Value);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        User? user = null;

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            try
            {
                user = await userRepository.GetByEmailAsync(
                    Email.Create(request.Email),
                    cancellationToken);
            }
            catch (ArgumentException)
            {
                // correo con formato inválido => no puede existir.
                user = null;
            }
        }

        if (user is null)
        {
            throw new UnauthorizedAccessException(
                "Correo electrónico o contraseña incorrectos.");
        }

        var utcNow = DateTimeOffset.UtcNow;

        if (user.IsLockedOut(utcNow))
        {
            throw new UnauthorizedAccessException(
                "Correo electrónico o contraseña incorrectos.");
        }

        var passwordValid = !string.IsNullOrWhiteSpace(request.Password)
            && passwordHasher.Verify(user.PasswordHash, request.Password);

        if (!passwordValid)
        {
            user.RegisterFailedAccess(utcNow);
            await userRepository.UpdateAsync(user, cancellationToken);

            throw new UnauthorizedAccessException(
                "Correo electrónico o contraseña incorrectos.");
        }

        if (user.AccessFailedCount > 0 || user.LockoutEnd is not null)
        {
            user.ResetAccessFailures();
            await userRepository.UpdateAsync(user, cancellationToken);
        }

        return tokenGenerator.Generate(user.Id, user.Email.Value);
    }

    public Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        // Autenticación stateless con JWT: no hay sesión de servidor que cerrar.
        // El cliente debe descartar el token. Los tokens emitidos siguen siendo
        // válidos hasta su expiración.
        return Task.CompletedTask;
    }
}
