using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Bridge.Infrastructure.Repositories;

public class AgentClientRepository : IAgentClientRepository
{
    private readonly BridgeDbContext _db;

    public AgentClientRepository(BridgeDbContext db) => _db = db;

    public async Task<AgentClient?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.AgentClients.Include(a => a.User).FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<AgentClient?> GetByApiKeyHashAsync(string apiKeyHash, CancellationToken ct)
        => await _db.AgentClients.Include(a => a.User).FirstOrDefaultAsync(a => a.ApiKeyHash == apiKeyHash, ct);

    public async Task<List<AgentClient>> GetByUserAsync(Guid userId, CancellationToken ct)
        => await _db.AgentClients.Where(a => a.UserId == userId).OrderByDescending(a => a.CreatedAt).ToListAsync(ct);

    public async Task<AgentClient> CreateAsync(AgentClient client, CancellationToken ct)
    {
        _db.AgentClients.Add(client);
        await _db.SaveChangesAsync(ct);
        return client;
    }

    public async Task UpdateAsync(AgentClient client, CancellationToken ct)
    {
        _db.AgentClients.Update(client);
        await _db.SaveChangesAsync(ct);
    }
}
