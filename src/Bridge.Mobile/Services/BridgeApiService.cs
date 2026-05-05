using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bridge.Mobile.Models;

namespace Bridge.Mobile.Services;

public class BridgeApiService
{
    private readonly HttpClient _http;
    private string? _token;

    public BridgeApiService()
    {
#if DEBUG
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        _http = new HttpClient(handler);
#else
        _http = new HttpClient();
#endif
        // Android emulator uses 10.0.2.2 to reach host localhost
        var defaultUrl = DeviceInfo.Platform == DevicePlatform.Android
            ? "https://10.0.2.2:5001"
            : "https://localhost:5001";
        var baseUrl = Preferences.Get("api_url", defaultUrl);
        _http.BaseAddress = new Uri(baseUrl);
    }

    public void SetToken(string token)
    {
        _token = token;
        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    public void UpdateBaseUrl(string url)
    {
        _http.BaseAddress = new Uri(url);
        Preferences.Set("api_url", url);
    }

    public bool IsAuthenticated => !string.IsNullOrEmpty(_token);

    public async Task<LoginModel?> LoginAsync(string email, string password)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login",
            new { email, password });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<LoginModel>();
        if (result != null)
        {
            SetToken(result.Token);
            await SecureStorage.SetAsync("auth_token", result.Token);
            Preferences.Set("user_id", result.UserId.ToString());
            Preferences.Set("display_name", result.DisplayName);
        }
        return result;
    }

    public async Task<LoginModel?> RegisterAsync(string displayName, string email, string password)
    {
        var response = await _http.PostAsJsonAsync("api/auth/register",
            new { displayName, email, password });
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<LoginModel>();
        if (result != null)
        {
            SetToken(result.Token);
            await SecureStorage.SetAsync("auth_token", result.Token);
            Preferences.Set("user_id", result.UserId.ToString());
            Preferences.Set("display_name", result.DisplayName);
        }
        return result;
    }

    public async Task<List<ApprovalRequestModel>> GetPendingRequestsAsync()
    {
        var response = await _http.GetAsync("api/requests/pending");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ApprovalRequestModel>>()
            ?? new List<ApprovalRequestModel>();
    }

    public async Task<List<ApprovalRequestModel>> GetHistoryAsync(int page = 1, int pageSize = 20)
    {
        var response = await _http.GetAsync($"api/requests/history?page={page}&pageSize={pageSize}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ApprovalRequestModel>>()
            ?? new List<ApprovalRequestModel>();
    }

    public async Task<ApprovalRequestModel?> GetRequestAsync(Guid id)
    {
        var response = await _http.GetAsync($"api/requests/{id}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ApprovalRequestModel>();
    }

    public async Task<ApprovalRequestModel?> AnswerRequestAsync(Guid id, AnswerModel answer)
    {
        var response = await _http.PostAsJsonAsync($"api/requests/{id}/answer", answer);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ApprovalRequestModel>();
    }

    public async Task MarkSeenAsync(Guid id)
    {
        await _http.PostAsync($"api/requests/{id}/seen", null);
    }

    public void Logout()
    {
        _token = null;
        _http.DefaultRequestHeaders.Authorization = null;
        SecureStorage.Remove("auth_token");
        Preferences.Remove("user_id");
        Preferences.Remove("display_name");
    }
}
