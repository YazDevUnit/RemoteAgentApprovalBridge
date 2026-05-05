using Bridge.Mobile.Services;
using Bridge.Mobile.ViewModels;
using Bridge.Mobile.Views;
using Microsoft.Extensions.Logging;

namespace Bridge.Mobile;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Services
		builder.Services.AddSingleton<BridgeApiService>();
		builder.Services.AddSingleton<SignalRService>();

		// ViewModels
		builder.Services.AddTransient<LoginViewModel>();
		builder.Services.AddTransient<PendingRequestsViewModel>();
		builder.Services.AddTransient<RequestDetailViewModel>();

		// Pages
		builder.Services.AddTransient<LoginPage>();
		builder.Services.AddTransient<PendingRequestsPage>();
		builder.Services.AddTransient<RequestDetailPage>();
		builder.Services.AddTransient<HistoryPage>();
		builder.Services.AddTransient<SettingsPage>();

		// Route registration
		Routing.RegisterRoute(nameof(RequestDetailPage), typeof(RequestDetailPage));

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
