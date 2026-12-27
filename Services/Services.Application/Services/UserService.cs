using System.ComponentModel.DataAnnotations;
using Services.Application.DTOs;
using Services.Application.DTOs.Users;
using Services.Application.Exceptions;
using Services.Application.Interfaces.Repositories;
using Services.Application.Interfaces.Services;
using Services.Domain.Entities;
using Services.Domain.Enums;
using Services.Domain.Security;
using Services.Domain.ValueObjects;

namespace Services.Application.Services;

public sealed class UserService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    ITeamRepository? teamRepository = null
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

    public async Task<PagedResponse<UserDirectoryItem>> SearchDirectoryAsync(
        Guid currentUserId,
        UserDirectoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ValidateUserId(currentUserId);

        var normalizedQuery = ValidateAndNormalizeDirectoryQuery(query);

        var (visibleUserIds, roles) = await GetVisibleUserIdsAsync(
            currentUserId,
            normalizedQuery.TeamId,
            cancellationToken);

        var (items, totalCount) = await userRepository.SearchByIdsAsync(
            visibleUserIds,
            normalizedQuery.Search,
            normalizedQuery.Page,
            normalizedQuery.PageSize,
            cancellationToken);

        var totalPages = (int)Math.Ceiling(
            totalCount / (double)normalizedQuery.PageSize);

        return new PagedResponse<UserDirectoryItem>(
            Items: items
                .Select(user => MapToDirectoryItem(
                    user,
                    roles.TryGetValue(user.Id, out var role) ? role : null))
                .ToList(),
            Page: normalizedQuery.Page,
            PageSize: normalizedQuery.PageSize,
            TotalCount: totalCount,
            TotalPages: totalPages);
    }

    public async Task<UserDirectoryItem> GetDirectoryUserAsync(
        Guid currentUserId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(currentUserId);
        ValidateUserId(userId);

        var (visibleUserIds, _) = await GetVisibleUserIdsAsync(
            currentUserId,
            teamId: null,
            cancellationToken);

        if (!visibleUserIds.Contains(userId))
        {
            throw new NotFoundException("El usuario no existe.");
        }

        var user = await userRepository.GetByIdAsync(
            userId,
            cancellationToken)
            ?? throw new NotFoundException("El usuario no existe.");

        return MapToDirectoryItem(user, teamRole: null);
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

        // phoneNumber: si se envía, reemplaza. En ambos, null => borrar; ausente => conservar.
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
            ChangeProfilePhoto(user, request.ProfilePhotoUrl.Value);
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
            ChangeProfilePhoto(user, request.ProfilePhotoUrl.Value);
        }

        if (request.TimeZone.HasValue)
        {
            ChangeTimeZone(user, request.TimeZone.Value);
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

        // Un token no basta para cambiar la contraseña: siempre se verifica la actual.
        if (string.IsNullOrWhiteSpace(currentPassword))
        {
            throw new ValidationException(
                "Para cambiar la contraseña debes enviar la actual.");
        }

        if (!passwordHasher.Verify(user.PasswordHash, currentPassword))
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

    private async Task<(
        IReadOnlyCollection<Guid> UserIds,
        IReadOnlyDictionary<Guid, TeamRole> Roles)>
        GetVisibleUserIdsAsync(
            Guid currentUserId,
            Guid? teamId,
            CancellationToken cancellationToken)
    {
        var userIds = new HashSet<Guid> { currentUserId };
        var roles = new Dictionary<Guid, TeamRole>();

        if (teamRepository is null)
        {
            return (userIds, roles);
        }

        if (teamId.HasValue)
        {
            var team = await teamRepository.GetByIdAsync(
                teamId.Value,
                cancellationToken)
                ?? throw new NotFoundException("El equipo no existe.");

            if (!team.Memberships.Any(
                    membership => membership.UserId == currentUserId))
            {
                throw new NotFoundException("El equipo no existe.");
            }

            foreach (var teamMembership in team.Memberships)
            {
                userIds.Add(teamMembership.UserId);
                roles[teamMembership.UserId] = teamMembership.Role;
            }

            return (userIds, roles);
        }

        var teams = await teamRepository.GetAllByUserIdAsync(
            currentUserId,
            cancellationToken);

        foreach (var team in teams)
        {
            foreach (var membership in team.Memberships)
            {
                userIds.Add(membership.UserId);
            }
        }

        return (userIds, roles);
    }

    private static UserDirectoryQuery ValidateAndNormalizeDirectoryQuery(
        UserDirectoryQuery query)
    {
        if (query.Page < 1)
        {
            throw new ValidationException(
                "La página debe ser mayor o igual a 1.");
        }

        if (query.PageSize < 1 || query.PageSize > 100)
        {
            throw new ValidationException(
                "El tamaño de página debe estar entre 1 y 100.");
        }

        if (query.TeamId == Guid.Empty)
        {
            throw new ValidationException(
                "El identificador del equipo no es válido.");
        }

        if (!string.IsNullOrWhiteSpace(query.Search)
            && query.Search.Trim().Length > 100)
        {
            throw new ValidationException(
                "La búsqueda no puede superar los 100 caracteres.");
        }

        return query with
        {
            Search = string.IsNullOrWhiteSpace(query.Search)
                ? null
                : query.Search.Trim()
        };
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

    private static void ChangeTimeZone(User user, string? timeZone)
    {
        try
        {
            user.ChangeTimeZone(timeZone ?? string.Empty);
        }
        catch (ArgumentException)
        {
            throw new ValidationException("La zona horaria no es válida.");
        }
    }

    // Aquí la foto solo se conserva o se quita; las nuevas se suben como archivo.
    // Si era un archivo de TaskFlow, lo elimina la limpieza periódica.
    private static void ChangeProfilePhoto(User user, string? photo)
    {
        if (string.IsNullOrWhiteSpace(photo))
        {
            user.ChangeProfilePhoto(null);
            return;
        }

        if (photo.Trim() != user.ProfilePhotoUrl?.Value)
        {
            throw new ValidationException(
                "Para cambiar la foto, súbela con PUT /api/users/me/photo.");
        }
    }

    private static void ValidateUserId(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ValidationException("El identificador del usuario es obligatorio.");
        }
    }

    internal static UserResponse MapToResponse(User user)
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
            TimeZone: user.TimeZone,
            CreatedAt: user.CreatedAt,
            UpdatedAt: user.UpdatedAt);
    }

    private static UserDirectoryItem MapToDirectoryItem(
        User user,
        TeamRole? teamRole)
    {
        return new UserDirectoryItem(
            Id: user.Id,
            FullName: user.FullName?.FullName,
            Email: user.Email.Value,
            ProfilePhotoUrl: user.ProfilePhotoUrl?.Value,
            TeamRole: teamRole);
    }
}
