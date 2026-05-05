using System.Windows.Input;
using Bridge.Mobile.Services;
using Bridge.Mobile.Views;

namespace Bridge.Mobile.ViewModels;

public class LoginViewModel : BaseViewModel
{
    private readonly BridgeApiService _apiService;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private string _errorMessage = string.Empty;

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        set => SetProperty(ref _errorMessage, value);
    }

    public ICommand LoginCommand { get; }

    public LoginViewModel(BridgeApiService apiService)
    {
        _apiService = apiService;
        Title = "Login";
        LoginCommand = new Command(async () => await LoginAsync());
    }

    private async Task LoginAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var result = await _apiService.LoginAsync(Email, Password);
            if (result != null)
            {
                if (Application.Current?.MainPage != null)
                    Application.Current.MainPage = new AppShell();
            }
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = ex.StatusCode == System.Net.HttpStatusCode.Unauthorized
                ? "Invalid email or password."
                : $"Connection error: {ex.Message}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
