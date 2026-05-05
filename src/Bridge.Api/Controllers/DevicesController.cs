using System.Security.Claims;
using Bridge.Application.DTOs.Requests;
using Bridge.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bridge.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DevicesController : ControllerBase
{
    private readonly DeviceService _deviceService;

    public DevicesController(DeviceService deviceService) => _deviceService = deviceService;

    private Guid GetUserId() => Guid.Parse(User.FindFirstValue("sub")!);

    [HttpPost]
    public async Task<IActionResult> Register(
        [FromBody] RegisterDeviceDto dto, CancellationToken ct)
    {
        var result = await _deviceService.RegisterDeviceAsync(GetUserId(), dto, ct);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var result = await _deviceService.GetDevicesAsync(GetUserId(), ct);
        return Ok(result);
    }

    [HttpPost("{id}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await _deviceService.DeactivateDeviceAsync(id, GetUserId(), ct);
        return NoContent();
    }
}
