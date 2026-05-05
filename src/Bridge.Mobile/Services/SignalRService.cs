using Bridge.Mobile.Models;
using Microsoft.AspNetCore.SignalR.Client;

namespace Bridge.Mobile.Services;

public class SignalRService : IAsyncDisposable
{
    private HubConnection? _connection;
    private readonly BridgeApiService _apiService;

    public event Action<ApprovalRequestModel>? RequestCreated;
    public event Action<ApprovalRequestModel>? RequestUpdated;
    public event Action<Guid>? RequestExpired;
    public event Action<bool>? ConnectionStatusChanged;

    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public SignalRService(BridgeApiService apiService) => _apiService = apiService;

    public async Task ConnectAsync(string token)
    {
        var defaultUrl = DeviceInfo.Platform == DevicePlatform.Android
            ? "https://10.0.2.2:5001"
            : "https://localhost:5001";
        var baseUrl = Preferences.Get("api_url", defaultUrl);

        _connection = new HubConnectionBuilder()
            .WithUrl($"{baseUrl}/hubs/approval", options =>
            {
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
#if DEBUG
                options.HttpMessageHandlerFactory = _ =>
                    new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true };
#endif
            })
            .WithAutomaticReconnect()
            .Build();

        _connection.On<ApprovalRequestModel>("RequestCreated", request =>
        {
            MainThread.BeginInvokeOnMainThread(() => RequestCreated?.Invoke(request));
        });

        _connection.On<ApprovalRequestModel>("RequestUpdated", request =>
        {
            MainThread.BeginInvokeOnMainThread(() => RequestUpdated?.Invoke(request));
        });

        _connection.On<object>("RequestExpired", data =>
        {
            // Parse requestId from the object
        });

        _connection.Reconnecting += _ =>
        {
            ConnectionStatusChanged?.Invoke(false);
            return Task.CompletedTask;
        };

        _connection.Reconnected += _ =>
        {
            ConnectionStatusChanged?.Invoke(true);
            return Task.CompletedTask;
        };

        _connection.Closed += _ =>
        {
            ConnectionStatusChanged?.Invoke(false);
            return Task.CompletedTask;
        };

        try
        {
            await _connection.StartAsync();
            ConnectionStatusChanged?.Invoke(true);
        }
        catch (Exception)
        {
            ConnectionStatusChanged?.Invoke(false);
        }
    }

    public async Task DisconnectAsync()
    {
        if (_connection != null)
        {
            await _connection.StopAsync();
            ConnectionStatusChanged?.Invoke(false);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection != null)
            await _connection.DisposeAsync();
    }
}
