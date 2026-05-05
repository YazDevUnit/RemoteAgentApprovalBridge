using Bridge.Domain.Enums;

namespace Bridge.Application.DTOs.Requests;

public class CreateApprovalRequestDto
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public RequestType RequestType { get; set; } = RequestType.Approval;
    public RiskLevel RiskLevel { get; set; } = RiskLevel.Low;
    public List<string>? Options { get; set; }
    public string? RecommendedOption { get; set; }
    public string? DefaultOption { get; set; }
    public int TimeoutSeconds { get; set; } = 300;
    public object? Context { get; set; }
    public string? CorrelationId { get; set; }
}
