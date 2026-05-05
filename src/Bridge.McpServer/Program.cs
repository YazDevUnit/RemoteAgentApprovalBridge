using Bridge.McpServer.Client;
using Bridge.McpServer.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);

// Configuration
var apiBaseUrl = Environment.GetEnvironmentVariable("BRIDGE_API_URL") ?? "https://localhost:5001";
var apiKey = Environment.GetEnvironmentVariable("BRIDGE_API_KEY") ?? "";

if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.Error.WriteLine("ERROR: BRIDGE_API_KEY environment variable is required.");
    Console.Error.WriteLine("Set it to your agent client API key from the Bridge API.");
    Environment.Exit(1);
}

// HTTP client for Bridge API
builder.Services.AddHttpClient<BridgeApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
    client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
    client.Timeout = TimeSpan.FromMinutes(10);
});

// Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// MCP Server
builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly(typeof(ApprovalTools).Assembly);

builder.Services.AddSingleton<ApprovalTools>();

var app = builder.Build();
await app.RunAsync();
