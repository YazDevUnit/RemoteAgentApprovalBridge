using Bridge.Mobile.Services;
using Bridge.Mobile.ViewModels;
using Bridge.Mobile.Views;

namespace Bridge.Mobile;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var apiService = Handler?.MauiContext?.Services.GetService<BridgeApiService>();
		var token = SecureStorage.GetAsync("auth_token").Result;

		if (!string.IsNullOrEmpty(token) && apiService != null)
		{
			apiService.SetToken(token);
			return new Window(new AppShell());
		}

		var loginVm = Handler?.MauiContext?.Services.GetService<LoginViewModel>();
		return new Window(new NavigationPage(new LoginPage(
			loginVm ?? new LoginViewModel(apiService ?? new BridgeApiService()))));
	}
}