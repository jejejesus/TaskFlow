using Services.Application.Interfaces.Repositories;
using Services.Domain.Entities;
using Services.Domain.ValueObjects;

namespace Services.UnitTests.Fakes;

public sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = new();

    public int UpdateCount { get; private set; }

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.FirstOrDefault(u => u.Id == userId));

    public Task<User?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.FirstOrDefault(u => u.Email == email));

    public Task<bool> ExistsByEmailAsync(Email email, Guid? excludeUserId = null, CancellationToken cancellationToken = default)
        => Task.FromResult(Users.Any(u => u.Email == email && (!excludeUserId.HasValue || u.Id != excludeUserId.Value)));

    public Task<IReadOnlyList<User>> GetByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<User>>(
            Users.Where(user => userIds.Contains(user.Id)).ToList());

    public Task<(IReadOnlyList<User> Items, int TotalCount)> SearchByIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = Users.Where(user => userIds.Contains(user.Id));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();

            query = query.Where(user =>
                (user.FullName?.FullName?.Contains(
                    term,
                    StringComparison.OrdinalIgnoreCase) ?? false)
                || user.Email.Value.Contains(
                    term,
                    StringComparison.OrdinalIgnoreCase));
        }

        var ordered = query
            .OrderBy(user => user.Name)
            .ThenBy(user => user.FirstSurname)
            .ThenBy(user => user.SecondSurname)
            .ThenBy(user => user.Id)
            .ToList();

        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Task.FromResult<(IReadOnlyList<User>, int)>(
            (items, ordered.Count));
    }

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        Users.Add(user);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        UpdateCount++;
        return Task.CompletedTask;
    }
}
