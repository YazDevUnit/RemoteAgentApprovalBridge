using Bridge.Domain.Enums;

namespace Bridge.Domain.Entities;

public class MobileDevice
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string? PushToken { get; set; }
    public DevicePlatform Platform { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeenAt { get; set; }

    public User User { get; set; } = null!;
}
