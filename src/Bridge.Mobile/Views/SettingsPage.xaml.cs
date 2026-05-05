using Bridge.Mobile.Services;

namespace Bridge.Mobile.Views;

public partial class SettingsPage : ContentPage
{
    private readonly BridgeApiService _apiService;
    private readonly SignalRService _signalR;

    public string DisplayName => Preferences.Get("display_name", "Unknown");
    public string ConnectionStatus => _signalR.IsConnected ? "🟢 Connected" : "🔴 Disconnected";

    public SettingsPage(BridgeApiService apiService, SignalRService signalR)
    {
        InitializeComponent();
        _apiService = apiService;
        _signalR = signalR;
        BindingContext = this;

        ApiUrlEntry.Text = Preferences.Get("api_url", "https://localhost:5001");
    }

    private void OnSaveUrl(object? sender, EventArgs e)
    {
        var url = ApiUrlEntry.Text?.Trim();
        if (!string.IsNullOrEmpty(url))
        {
            _apiService.UpdateBaseUrl(url);
            DisplayAlert("Saved", "API URL updated.", "OK");
        }
    }

    private async void OnLogout(object? sender, EventArgs e)
    {
        _apiService.Logout();
        await _signalR.DisconnectAsync();
        if (Application.Current != null)
            Application.Current.MainPage = new NavigationPage(
                new LoginPage(new ViewModels.LoginViewModel(_apiService)));
    }
}
