using Bridge.Domain.Enums;

namespace Bridge.Domain.Entities;

public class AuditLog
{
    public Guid Id { get; set; }
    public AuditEventType EventType { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public Guid? UserId { get; set; }
    public Guid? AgentClientId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? DataJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
}
