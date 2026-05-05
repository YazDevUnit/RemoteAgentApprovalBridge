using Bridge.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Bridge.Infrastructure.Services;

/// <summary>
/// No-op push notification service for local development.
/// Replace with Firebase/APNS implementation for production.
/// </summary>
public class LocalPushNotificationService : IPushNotificationService
{
    private readonly ILogger<LocalPushNotificationService> _logger;

    public LocalPushNotificationService(ILogger<LocalPushNotificationService> logger)
        => _logger = logger;

    public Task SendAsync(string pushToken, string title, string body, CancellationToken ct)
    {
        _logger.LogInformation(
            "[LOCAL PUSH] To: {Token} | Title: {Title} | Body: {Body}",
            pushToken[..Math.Min(8, pushToken.Length)] + "...", title, body);
        return Task.CompletedTask;
    }
}
