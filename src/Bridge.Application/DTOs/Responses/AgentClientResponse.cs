namespace Bridge.Application.DTOs.Responses;

public class AgentClientResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public string ApiKeyPrefix { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastSeenAt { get; set; }
    public string? RawApiKey { get; set; }
}
