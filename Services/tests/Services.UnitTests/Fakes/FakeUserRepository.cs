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
