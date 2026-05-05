using Bridge.Domain.Entities;

namespace Bridge.Application.Interfaces;

public interface IMobileDeviceRepository
{
    Task<MobileDevice?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<MobileDevice>> GetByUserAsync(Guid userId, CancellationToken ct = default);
    Task<MobileDevice> CreateAsync(MobileDevice device, CancellationToken ct = default);
    Task UpdateAsync(MobileDevice device, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
