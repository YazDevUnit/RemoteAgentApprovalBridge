using Bridge.Domain.Enums;

namespace Bridge.Application.DTOs.Requests;

public class RegisterDeviceDto
{
    public string DeviceName { get; set; } = string.Empty;
    public string? PushToken { get; set; }
    public DevicePlatform Platform { get; set; }
}
