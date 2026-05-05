namespace Bridge.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<MobileDevice> MobileDevices { get; set; } = new List<MobileDevice>();
    public ICollection<AgentClient> AgentClients { get; set; } = new List<AgentClient>();
}
