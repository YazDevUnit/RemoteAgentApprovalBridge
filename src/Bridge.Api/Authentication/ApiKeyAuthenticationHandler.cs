using System.Security.Claims;
using System.Text.Encodings.Web;
using Bridge.Application.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Bridge.Api.Authentication;

public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly AgentClientService _agentService;

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        AgentClientService agentService)
        : base(options, logger, encoder)
    {
        _agentService = agentService;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Api-Key", out var apiKeyValues))
            return AuthenticateResult.NoResult();

        var apiKey = apiKeyValues.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(apiKey))
            return AuthenticateResult.Fail("API key is empty.");

        var client = await _agentService.ValidateApiKeyAsync(apiKey, Context.RequestAborted);
        if (client == null)
            return AuthenticateResult.Fail("Invalid or inactive API key.");

        var claims = new[]
        {
            new Claim("agentClientId", client.Id.ToString()),
            new Claim("agentName", client.Name),
            new Claim("sub", client.UserId.ToString())
        };

        var identity = new ClaimsIdentity(claims, "ApiKey");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, "ApiKey");

        return AuthenticateResult.Success(ticket);
    }
}
