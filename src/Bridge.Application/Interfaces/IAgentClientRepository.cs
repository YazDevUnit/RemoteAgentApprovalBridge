using Bridge.Domain.Entities;

namespace Bridge.Application.Interfaces;

public interface IAgentClientRepository
{
    Task<AgentClient?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<AgentClient?> GetByApiKeyHashAsync(string apiKeyHash, CancellationToken ct = default);
    Task<List<AgentClient>> GetByUserAsync(Guid userId, CancellationToken ct = default);
    Task<AgentClient> CreateAsync(AgentClient client, CancellationToken ct = default);
    Task UpdateAsync(AgentClient client, CancellationToken ct = default);
}
