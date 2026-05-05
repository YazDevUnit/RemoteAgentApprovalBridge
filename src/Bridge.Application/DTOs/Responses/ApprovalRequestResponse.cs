using Bridge.Domain.Enums;

namespace Bridge.Application.DTOs.Responses;

public class ApprovalRequestResponse
{
    public Guid Id { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public RequestType RequestType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public object? Context { get; set; }
    public List<string>? Options { get; set; }
    public string? RecommendedOption { get; set; }
    public string? DefaultOption { get; set; }
    public RiskLevel RiskLevel { get; set; }
    public RequestStatus Status { get; set; }
    public string AgentName { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? SeenAt { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? AnswerText { get; set; }
    public object? AnswerData { get; set; }
    public string? ErrorMessage { get; set; }
    public int RemainingSeconds { get; set; }
}
