using Bridge.Domain.Enums;

namespace Bridge.Domain.Entities;

public class ApprovalRequest
{
    public Guid Id { get; set; }
    public Guid AgentClientId { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public RequestType RequestType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ContextJson { get; set; }
    public string? OptionsJson { get; set; }
    public string? RecommendedOption { get; set; }
    public string? DefaultOption { get; set; }
    public RiskLevel RiskLevel { get; set; } = RiskLevel.Low;
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeliveredAt { get; set; }
    public DateTime? SeenAt { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? AnswerJson { get; set; }
    public string? AnswerText { get; set; }
    public string? ErrorMessage { get; set; }

    public AgentClient AgentClient { get; set; } = null!;

    public bool IsTerminal => Status is RequestStatus.Answered
        or RequestStatus.Expired
        or RequestStatus.Cancelled
        or RequestStatus.Failed;

    public bool CanBeAnswered => Status is RequestStatus.Pending
        or RequestStatus.Delivered
        or RequestStatus.Seen;

    public void MarkDelivered()
    {
        if (IsTerminal) return;
        Status = RequestStatus.Delivered;
        DeliveredAt = DateTime.UtcNow;
    }

    public void MarkSeen()
    {
        if (IsTerminal) return;
        Status = RequestStatus.Seen;
        SeenAt = DateTime.UtcNow;
    }

    public void Answer(string? selectedOption, string? answerText, string? answerJson)
    {
        if (!CanBeAnswered)
            throw new InvalidOperationException($"Cannot answer request in status {Status}.");

        Status = RequestStatus.Answered;
        AnsweredAt = DateTime.UtcNow;
        AnswerText = answerText;
        AnswerJson = answerJson;

        if (selectedOption != null && AnswerJson == null)
        {
            AnswerJson = System.Text.Json.JsonSerializer.Serialize(new { selectedOption });
        }
    }

    public void Expire()
    {
        if (IsTerminal) return;
        Status = RequestStatus.Expired;
    }

    public void Cancel()
    {
        if (IsTerminal) return;
        Status = RequestStatus.Cancelled;
    }

    public void Fail(string errorMessage)
    {
        if (IsTerminal) return;
        Status = RequestStatus.Failed;
        ErrorMessage = errorMessage;
    }
}
