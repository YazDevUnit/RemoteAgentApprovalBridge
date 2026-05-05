using System.ComponentModel;
using Bridge.Application.DTOs.Requests;
using Bridge.Domain.Enums;
using Bridge.McpServer.Client;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace Bridge.McpServer.Tools;

[McpServerToolType]
public class ApprovalTools
{
    private readonly BridgeApiClient _apiClient;
    private readonly ILogger<ApprovalTools> _logger;

    public ApprovalTools(BridgeApiClient apiClient, ILogger<ApprovalTools> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [McpServerTool(Name = "request_user_approval"),
     Description("Request approval from the user for a potentially risky or important operation. " +
        "Use this when you need explicit permission before proceeding with deletions, deployments, " +
        "security changes, or other significant actions.")]
    public async Task<string> RequestUserApproval(
        [Description("Short descriptive title for the approval request")] string title,
        [Description("Detailed message explaining what needs approval and why")] string message,
        [Description("Risk level: Low, Medium, High, or Critical")] string riskLevel = "Medium",
        [Description("JSON array of available options, e.g. [\"approve\",\"deny\",\"approve_with_conditions\"]")]
        string? options = null,
        [Description("The recommended option")] string? recommendedOption = null,
        [Description("The default option if user does not respond before timeout")] string? defaultOption = "deny",
        [Description("Timeout in seconds to wait for user response")] int timeoutSeconds = 300,
        [Description("JSON object with additional context (affected files, reason, reversibility, etc.)")]
        string? context = null,
        [Description("Optional correlation ID to track this request")] string? correlationId = null,
        CancellationToken ct = default)
    {
        var dto = new CreateApprovalRequestDto
        {
            Title = title,
            Message = message,
            RequestType = RequestType.Approval,
            RiskLevel = ParseRiskLevel(riskLevel),
            Options = ParseOptions(options) ?? new List<string> { "approve", "deny", "approve_with_conditions" },
            RecommendedOption = recommendedOption,
            DefaultOption = defaultOption,
            TimeoutSeconds = timeoutSeconds,
            Context = context != null ? System.Text.Json.JsonSerializer.Deserialize<object>(context) : null,
            CorrelationId = correlationId
        };

        return await CreateAndWaitAsync(dto, timeoutSeconds, ct);
    }

    [McpServerTool(Name = "request_user_choice"),
     Description("Present multiple choices to the user and wait for their selection. " +
        "Use when there are multiple valid approaches and you need the user to decide.")]
    public async Task<string> RequestUserChoice(
        [Description("Short title describing the choice")] string title,
        [Description("Detailed message explaining the choices")] string message,
        [Description("JSON array of choices, e.g. [\"Option A\",\"Option B\",\"Option C\"]")] string options,
        [Description("The recommended choice")] string? recommendedOption = null,
        [Description("Timeout in seconds")] int timeoutSeconds = 300,
        [Description("JSON context object")] string? context = null,
        CancellationToken ct = default)
    {
        var dto = new CreateApprovalRequestDto
        {
            Title = title,
            Message = message,
            RequestType = RequestType.Choice,
            RiskLevel = RiskLevel.Low,
            Options = ParseOptions(options) ?? new List<string>(),
            RecommendedOption = recommendedOption,
            DefaultOption = null,
            TimeoutSeconds = timeoutSeconds,
            Context = context != null ? System.Text.Json.JsonSerializer.Deserialize<object>(context) : null
        };

        return await CreateAndWaitAsync(dto, timeoutSeconds, ct);
    }

    [McpServerTool(Name = "request_free_text_instruction"),
     Description("Ask the user for free-text input or instructions. " +
        "Use when you need specific guidance, configuration values, or custom instructions from the user.")]
    public async Task<string> RequestFreeTextInstruction(
        [Description("Short title for the instruction request")] string title,
        [Description("Detailed message explaining what input you need")] string message,
        [Description("Timeout in seconds")] int timeoutSeconds = 300,
        [Description("JSON context object")] string? context = null,
        CancellationToken ct = default)
    {
        var dto = new CreateApprovalRequestDto
        {
            Title = title,
            Message = message,
            RequestType = RequestType.FreeText,
            RiskLevel = RiskLevel.Low,
            TimeoutSeconds = timeoutSeconds,
            Context = context != null ? System.Text.Json.JsonSerializer.Deserialize<object>(context) : null
        };

        return await CreateAndWaitAsync(dto, timeoutSeconds, ct);
    }

    [McpServerTool(Name = "notify_user"),
     Description("Send a notification to the user without waiting for a response. " +
        "Use for status updates, progress reports, or informational messages.")]
    public async Task<string> NotifyUser(
        [Description("Notification title")] string title,
        [Description("Notification message")] string message,
        [Description("Risk level for visual priority")] string riskLevel = "Low",
        [Description("JSON context object")] string? context = null,
        CancellationToken ct = default)
    {
        var dto = new CreateApprovalRequestDto
        {
            Title = title,
            Message = message,
            RequestType = RequestType.Notification,
            RiskLevel = ParseRiskLevel(riskLevel),
            TimeoutSeconds = 3600,
            Context = context != null ? System.Text.Json.JsonSerializer.Deserialize<object>(context) : null
        };

        try
        {
            var result = await _apiClient.CreateRequestAsync(dto, ct);
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                status = "sent",
                requestId = result?.Id,
                message = "Notification sent successfully."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send notification");
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                status = "failed",
                message = $"Failed to send notification: {ex.Message}"
            });
        }
    }

    [McpServerTool(Name = "get_pending_requests"),
     Description("Get all pending approval requests. Use for debugging and recovery.")]
    public async Task<string> GetPendingRequests(CancellationToken ct = default)
    {
        try
        {
            var requests = await _apiClient.GetPendingRequestsAsync(ct);
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                status = "success",
                count = requests?.Count ?? 0,
                requests
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get pending requests");
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                status = "failed",
                message = $"Failed to get pending requests: {ex.Message}"
            });
        }
    }

    [McpServerTool(Name = "cancel_request"),
     Description("Cancel a pending approval request by its ID.")]
    public async Task<string> CancelRequest(
        [Description("The request ID to cancel")] string requestId,
        CancellationToken ct = default)
    {
        try
        {
            if (!Guid.TryParse(requestId, out var id))
                return System.Text.Json.JsonSerializer.Serialize(new
                {
                    status = "failed",
                    message = "Invalid request ID format."
                });

            var result = await _apiClient.CancelRequestAsync(id, ct);
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                status = "cancelled",
                requestId = result?.Id
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cancel request {RequestId}", requestId);
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                status = "failed",
                message = $"Failed to cancel request: {ex.Message}"
            });
        }
    }

    private async Task<string> CreateAndWaitAsync(
        CreateApprovalRequestDto dto, int timeoutSeconds, CancellationToken ct)
    {
        try
        {
            _logger.LogInformation("Creating {Type} request: {Title}", dto.RequestType, dto.Title);

            var result = await _apiClient.CreateRequestAsync(dto, ct);
            if (result == null)
                return System.Text.Json.JsonSerializer.Serialize(new
                {
                    status = "failed",
                    message = "Failed to create request."
                });

            _logger.LogInformation("Request {RequestId} created. Waiting for response...", result.Id);

            var response = await _apiClient.WaitForResponseAsync(result.Id, timeoutSeconds, ct);
            if (response == null)
                return System.Text.Json.JsonSerializer.Serialize(new
                {
                    status = "failed",
                    message = "Failed to get response."
                });

            _logger.LogInformation("Request {RequestId} resolved with status: {Status}",
                result.Id, response.Status);

            return System.Text.Json.JsonSerializer.Serialize(response);
        }
        catch (OperationCanceledException)
        {
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                status = "cancelled",
                message = "Operation was cancelled."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing {Type} request", dto.RequestType);
            return System.Text.Json.JsonSerializer.Serialize(new
            {
                status = "failed",
                message = $"Error: {ex.Message}"
            });
        }
    }

    private static RiskLevel ParseRiskLevel(string level) => level?.ToLower() switch
    {
        "low" => RiskLevel.Low,
        "medium" => RiskLevel.Medium,
        "high" => RiskLevel.High,
        "critical" => RiskLevel.Critical,
        _ => RiskLevel.Medium
    };

    private static List<string>? ParseOptions(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson)) return null;
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<List<string>>(optionsJson);
        }
        catch
        {
            return null;
        }
    }
}
