namespace Bridge.Application.DTOs.Responses;

public class McpToolResponse
{
    public string Status { get; set; } = string.Empty;
    public string? SelectedOption { get; set; }
    public string? AnswerText { get; set; }
    public string? ExtraInstruction { get; set; }
    public string? DefaultOption { get; set; }
    public string? Message { get; set; }
    public DateTime? AnsweredAt { get; set; }
    public Guid? RequestId { get; set; }
}
