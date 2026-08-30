using Jira.Api;
using Jira.Api.Models;
using JiraMcpServer.Configuration;
using JiraMcpServer.Jira;
using JiraMcpServer.Mcp.Tools;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);

// Ensure stdout is clean for MCP JSON-RPC messages; redirect all logs to stderr
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => { options.LogToStandardErrorThreshold = LogLevel.Trace; });

// Configure strongly-typed Jira options
builder.Services.AddJiraConfiguration(builder.Configuration);

// Register Jira.Api JiraClient configured with Personal Access Token (Bearer)
builder.Services.AddSingleton<JiraClient>(sp =>
{
    var options = sp.GetRequiredService<IOptions<JiraOptions>>().Value;
    var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
    return JiraClient.CreateRestClient(options.Url, options.ApiToken, settings);
});

// Register IJiraService application layer
builder.Services.AddSingleton<IJiraService, JiraService>();

// Register MCP Server Tools
builder.Services.AddSingleton<JiraTools>();

// Configure MCP Server with standard Stdio transport
builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new()
        {
            Name = "jira-mcp-server",
            Version = "1.0.0"
        };
    })
    .WithStdioServerTransport()
    .WithTools<JiraTools>();

var app = builder.Build();
await app.RunAsync();