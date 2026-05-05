namespace Bridge.Application.Interfaces;

public interface IPushNotificationService
{
    Task SendAsync(string pushToken, string title, string body, CancellationToken ct = default);
}
