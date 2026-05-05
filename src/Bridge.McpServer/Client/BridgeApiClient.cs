using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Bridge.Application.DTOs.Requests;
using Bridge.Application.DTOs.Responses;
using Microsoft.Extensions.Logging;

namespace Bridge.McpServer.Client;

public class BridgeApiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<BridgeApiClient> _logger;

    public BridgeApiClient(HttpClient http, ILogger<BridgeApiClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public void SetApiKey(string apiKey)
    {
        _http.DefaultRequestHeaders.Remove("X-Api-Key");
        _http.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
    }

    public async Task<ApprovalRequestResponse?> CreateRequestAsync(
        CreateApprovalRequestDto dto, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("api/requests", dto, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ApprovalRequestResponse>(ct);
    }

    public async Task<McpToolResponse?> WaitForResponseAsync(
        Guid requestId, int timeoutSeconds, CancellationToken ct)
    {
        var response = await _http.GetAsync(
            $"api/requests/{requestId}/wait?timeoutSeconds={timeoutSeconds}", ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<McpToolResponse>(ct);
    }

    public async Task<ApprovalRequestResponse?> CancelRequestAsync(
        Guid requestId, CancellationToken ct)
    {
        var response = await _http.PostAsync($"api/requests/{requestId}/cancel", null, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ApprovalRequestResponse>(ct);
    }

    public async Task<List<ApprovalRequestResponse>?> GetPendingRequestsAsync(CancellationToken ct)
    {
        var response = await _http.GetAsync("api/requests/pending", ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ApprovalRequestResponse>>(ct);
    }
}
