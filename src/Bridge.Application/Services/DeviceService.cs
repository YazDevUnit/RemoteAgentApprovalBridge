using Bridge.Application.DTOs.Requests;
using Bridge.Application.Exceptions;
using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Bridge.Application.Services;

public class DeviceService
{
    private readonly IMobileDeviceRepository _deviceRepo;
    private readonly IAuditLogRepository _auditRepo;
    private readonly ILogger<DeviceService> _logger;

    public DeviceService(
        IMobileDeviceRepository deviceRepo,
        IAuditLogRepository auditRepo,
        ILogger<DeviceService> logger)
    {
        _deviceRepo = deviceRepo;
        _auditRepo = auditRepo;
        _logger = logger;
    }

    public async Task<MobileDevice> RegisterDeviceAsync(
        Guid userId, RegisterDeviceDto dto, CancellationToken ct)
    {
        var device = new MobileDevice
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            DeviceName = dto.DeviceName,
            PushToken = dto.PushToken,
            Platform = dto.Platform,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            LastSeenAt = DateTime.UtcNow
        };

        await _deviceRepo.CreateAsync(device, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.DeviceRegistered,
            EntityType = nameof(MobileDevice),
            EntityId = device.Id,
            UserId = userId,
            Message = $"Device '{device.DeviceName}' registered",
            CreatedAt = DateTime.UtcNow
        }, ct);

        _logger.LogInformation("Device {DeviceName} registered for user {UserId}", dto.DeviceName, userId);
        return device;
    }

    public async Task<List<MobileDevice>> GetDevicesAsync(Guid userId, CancellationToken ct)
    {
        return await _deviceRepo.GetByUserAsync(userId, ct);
    }

    public async Task DeactivateDeviceAsync(Guid deviceId, Guid userId, CancellationToken ct)
    {
        var device = await _deviceRepo.GetByIdAsync(deviceId, ct)
            ?? throw new NotFoundException("MobileDevice", deviceId);

        if (device.UserId != userId)
            throw new ForbiddenException("You do not own this device.");

        device.IsActive = false;
        await _deviceRepo.UpdateAsync(device, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.DeviceDeactivated,
            EntityType = nameof(MobileDevice),
            EntityId = device.Id,
            UserId = userId,
            Message = $"Device '{device.DeviceName}' deactivated",
            CreatedAt = DateTime.UtcNow
        }, ct);
    }
}
