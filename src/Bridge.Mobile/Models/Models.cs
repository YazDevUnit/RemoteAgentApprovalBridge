namespace Bridge.Mobile.Models;

public class ApprovalRequestModel
{
    public Guid Id { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public object? Context { get; set; }
    public List<string>? Options { get; set; }
    public string? RecommendedOption { get; set; }
    public string? DefaultOption { get; set; }
    public string RiskLevel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string AgentName { get; set; } = string.Empty;
    public string MachineName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? AnswerText { get; set; }
    public string? ErrorMessage { get; set; }
    public int RemainingSeconds { get; set; }

    public Color RiskColor => RiskLevel?.ToLower() switch
    {
        "critical" => Colors.DarkRed,
        "high" => Colors.OrangeRed,
        "medium" => Colors.Orange,
        _ => Colors.Green
    };

    public string TimeDisplay => RemainingSeconds > 0
        ? $"{RemainingSeconds / 60}m {RemainingSeconds % 60}s remaining"
        : "Expired";

    public bool IsPending => Status is "Pending" or "Delivered" or "Seen";
}

public class LoginModel
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
}

public class AnswerModel
{
    public string? SelectedOption { get; set; }
    public string? AnswerText { get; set; }
    public string? ExtraInstruction { get; set; }
}
