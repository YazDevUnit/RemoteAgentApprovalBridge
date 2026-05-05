using System.Security.Claims;
using Bridge.Application.DTOs.Requests;
using Bridge.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bridge.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AgentClientsController : ControllerBase
{
    private readonly AgentClientService _agentService;

    public AgentClientsController(AgentClientService agentService)
        => _agentService = agentService;

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue("sub")!);

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateAgentClientDto dto, CancellationToken ct)
    {
        var result = await _agentService.CreateAgentClientAsync(GetUserId(), dto, ct);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var result = await _agentService.GetAgentClientsAsync(GetUserId(), ct);
        return Ok(result);
    }

    [HttpPost("{id}/rotate-key")]
    public async Task<IActionResult> RotateKey(Guid id, CancellationToken ct)
    {
        var result = await _agentService.RotateApiKeyAsync(id, GetUserId(), ct);
        return Ok(result);
    }

    [HttpPost("{id}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await _agentService.DeactivateAsync(id, GetUserId(), ct);
        return NoContent();
    }
}
