using System.Security.Claims;
using Bridge.Application.DTOs.Requests;
using Bridge.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bridge.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RequestsController : ControllerBase
{
    private readonly ApprovalRequestService _requestService;

    public RequestsController(ApprovalRequestService requestService)
        => _requestService = requestService;

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue("sub")!);

    /// <summary>
    /// Create a new approval request (agent endpoint, API key auth).
    /// </summary>
    [HttpPost]
    [Authorize(AuthenticationSchemes = "ApiKey")]
    public async Task<IActionResult> Create(
        [FromBody] CreateApprovalRequestDto dto, CancellationToken ct)
    {
        var agentClientId = Guid.Parse(User.FindFirstValue("agentClientId")!);
        var result = await _requestService.CreateRequestAsync(agentClientId, dto, ct);
        return Ok(result);
    }

    /// <summary>
    /// Get pending requests for the authenticated mobile user.
    /// </summary>
    [HttpGet("pending")]
    [Authorize]
    public async Task<IActionResult> GetPending(CancellationToken ct)
    {
        var result = await _requestService.GetPendingRequestsAsync(GetUserId(), ct);
        return Ok(result);
    }

    /// <summary>
    /// Get request history.
    /// </summary>
    [HttpGet("history")]
    [Authorize]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var result = await _requestService.GetHistoryAsync(GetUserId(), page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>
    /// Get a specific request by ID (supports both JWT and API key auth).
    /// </summary>
    [HttpGet("{id}")]
    [Authorize(AuthenticationSchemes = "Bearer,ApiKey")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _requestService.GetRequestAsync(id, ct);
        return Ok(result);
    }

    /// <summary>
    /// Answer a request (mobile user).
    /// </summary>
    [HttpPost("{id}/answer")]
    [Authorize]
    public async Task<IActionResult> Answer(
        Guid id, [FromBody] AnswerRequestDto dto, CancellationToken ct)
    {
        var result = await _requestService.AnswerRequestAsync(id, GetUserId(), dto, ct);
        return Ok(result);
    }

    /// <summary>
    /// Mark request as seen.
    /// </summary>
    [HttpPost("{id}/seen")]
    [Authorize]
    public async Task<IActionResult> MarkSeen(Guid id, CancellationToken ct)
    {
        await _requestService.MarkSeenAsync(id, GetUserId(), ct);
        return NoContent();
    }

    /// <summary>
    /// Cancel a request (agent endpoint).
    /// </summary>
    [HttpPost("{id}/cancel")]
    [Authorize(AuthenticationSchemes = "ApiKey")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var agentClientId = Guid.Parse(User.FindFirstValue("agentClientId")!);
        var result = await _requestService.CancelRequestAsync(id, agentClientId, ct);
        return Ok(result);
    }

    /// <summary>
    /// Wait for a response to a request (agent polling endpoint).
    /// </summary>
    [HttpGet("{id}/wait")]
    [Authorize(AuthenticationSchemes = "ApiKey")]
    public async Task<IActionResult> WaitForResponse(
        Guid id, [FromQuery] int timeoutSeconds = 300, CancellationToken ct = default)
    {
        var result = await _requestService.WaitForResponseAsync(id, timeoutSeconds, ct);
        return Ok(result);
    }
}
