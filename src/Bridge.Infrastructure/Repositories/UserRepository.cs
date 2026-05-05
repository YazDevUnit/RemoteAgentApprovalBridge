using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Bridge.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly BridgeDbContext _db;

    public UserRepository(BridgeDbContext db) => _db = db;

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<User?> GetByEmailAsync(string email, CancellationToken ct)
        => await _db.Users.FirstOrDefaultAsync(u => u.Email == email.ToLowerInvariant(), ct);

    public async Task<User> CreateAsync(User user, CancellationToken ct)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return user;
    }

    public async Task UpdateAsync(User user, CancellationToken ct)
    {
        _db.Users.Update(user);
        await _db.SaveChangesAsync(ct);
    }
}
