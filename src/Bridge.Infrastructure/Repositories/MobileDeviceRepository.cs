using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Bridge.Infrastructure.Repositories;

public class MobileDeviceRepository : IMobileDeviceRepository
{
    private readonly BridgeDbContext _db;

    public MobileDeviceRepository(BridgeDbContext db) => _db = db;

    public async Task<MobileDevice?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.MobileDevices.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<List<MobileDevice>> GetByUserAsync(Guid userId, CancellationToken ct)
        => await _db.MobileDevices.Where(d => d.UserId == userId).ToListAsync(ct);

    public async Task<MobileDevice> CreateAsync(MobileDevice device, CancellationToken ct)
    {
        _db.MobileDevices.Add(device);
        await _db.SaveChangesAsync(ct);
        return device;
    }

    public async Task UpdateAsync(MobileDevice device, CancellationToken ct)
    {
        _db.MobileDevices.Update(device);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var device = await _db.MobileDevices.FindAsync(new object[] { id }, ct);
        if (device != null)
        {
            _db.MobileDevices.Remove(device);
            await _db.SaveChangesAsync(ct);
        }
    }
}
