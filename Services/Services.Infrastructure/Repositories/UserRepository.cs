using Microsoft.EntityFrameworkCore;
using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;
using Services.Infrastructure.Persistence;

namespace Services.Infrastructure.Repositories;

public sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    public async Task<User?> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Users
            .FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(
        Email email,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        return await dbContext.Users
            .FirstOrDefaultAsync(user => user.Email == email, cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        Email email,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        return await dbContext.Users
            .AnyAsync(
                user => user.Email == email
                    && (!excludeUserId.HasValue || user.Id != excludeUserId.Value),
                cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        if (userIds.Count == 0)
        {
            return Array.Empty<User>();
        }

        var ids = userIds.ToList();

        return await dbContext.Users
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> SearchByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userIds);

        var ids = userIds.ToList();

        IQueryable<User> users = dbContext.Users
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();

            Email? email = null;

            try
            {
                email = Email.Create(term);
            }
            catch (ArgumentException)
            {
                // La búsqueda no es un correo exacto; se busca por nombre.
            }

            users = email is null
                ? users.Where(user =>
                    (user.Name != null && user.Name.ToLower().Contains(term))
                    || (user.FirstSurname != null
                        && user.FirstSurname.ToLower().Contains(term))
                    || (user.SecondSurname != null
                        && user.SecondSurname.ToLower().Contains(term)))
                : users.Where(user =>
                    (user.Name != null && user.Name.ToLower().Contains(term))
                    || (user.FirstSurname != null
                        && user.FirstSurname.ToLower().Contains(term))
                    || (user.SecondSurname != null
                        && user.SecondSurname.ToLower().Contains(term))
                    || user.Email == email);
        }

        var totalCount = await users.CountAsync(cancellationToken);

        var items = await users
            .OrderBy(user => user.Name)
            .ThenBy(user => user.FirstSurname)
            .ThenBy(user => user.SecondSurname)
            .ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        await dbContext.Users.AddAsync(user, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
