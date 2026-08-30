using System.IO.Pipelines;
using System.Text;
using System.Text.Json;
using JiraMcpServer.Configuration;
using JiraMcpServer.Jira;
using JiraMcpServer.Jira.Models;
using JiraMcpServer.Mcp.Tools;
using JiraMcpServer.Tests.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace JiraMcpServer.Tests.Mcp;

public class McpServerProtocolTests
{
    [Fact]
    public async Task McpServer_HandlesInitialize_AndListsAllJiraTools()
    {
        var inPipe = new Pipe();
        var outPipe = new Pipe();

        var initReq =
            "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2024-11-05\",\"capabilities\":{},\"clientInfo\":{\"name\":\"test-client\",\"version\":\"1.0\"}}}\n";
        var listToolsReq = "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\",\"params\":{}}\n";

        await inPipe.Writer.WriteAsync(Encoding.UTF8.GetBytes(initReq + listToolsReq));

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();

        var fakeService = new FakeJiraService();
        builder.Services.AddSingleton<IJiraService>(fakeService);
        builder.Services.AddSingleton<JiraTools>();

        builder.Services.AddMcpServer()
            .WithStreamServerTransport(inPipe.Reader.AsStream(), outPipe.Writer.AsStream())
            .WithTools<JiraTools>();

        var app = builder.Build();
        var cts = new CancellationTokenSource();
        _ = app.RunAsync(cts.Token);

        var reader = new StreamReader(outPipe.Reader.AsStream());

        // Read 2 JSON-RPC responses
        var line1 = await reader.ReadLineAsync();
        var line2 = await reader.ReadLineAsync();

        cts.Cancel();

        Assert.NotNull(line1);
        Assert.NotNull(line2);

        using var doc1 = JsonDocument.Parse(line1);
        using var doc2 = JsonDocument.Parse(line2);

        // One is initialize, one is tools/list
        var responses = new[] { doc1.RootElement, doc2.RootElement };
        var toolsListResp = responses.FirstOrDefault(r =>
            r.TryGetProperty("result", out var res) && res.TryGetProperty("tools", out _));

        Assert.True(toolsListResp.ValueKind != JsonValueKind.Undefined, "Expected tools/list response");
        var tools = toolsListResp.GetProperty("result").GetProperty("tools");

        var toolNames = new List<string>();
        foreach (var tool in tools.EnumerateArray())
        {
            toolNames.Add(tool.GetProperty("name").GetString()!);
        }

        Assert.Contains("jira_get_issue", toolNames);
        Assert.Contains("jira_search_issues", toolNames);
        Assert.Contains("jira_get_issue_comments", toolNames);
        Assert.Contains("jira_get_project", toolNames);
        Assert.Contains("jira_get_issue_worklogs", toolNames);
        Assert.Contains("jira_get_issue_transitions", toolNames);
        Assert.Equal(6, toolNames.Count);
    }

    [Fact]
    public async Task McpServer_ExecutesGetIssueToolCall_Successfully()
    {
        var inPipe = new Pipe();
        var outPipe = new Pipe();

        var initReq =
            "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2024-11-05\",\"capabilities\":{},\"clientInfo\":{\"name\":\"test-client\",\"version\":\"1.0\"}}}\n";
        var callReq =
            "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"jira_get_issue\",\"arguments\":{\"issueKey\":\"PROJ-505\"}}}\n";

        await inPipe.Writer.WriteAsync(Encoding.UTF8.GetBytes(initReq + callReq));

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();

        var fakeService = new FakeJiraService
        {
            GetIssueHandler = key => Task.FromResult(new JiraIssue
            {
                Key = key,
                Summary = "Integration Test Issue",
                Status = "In Review",
                Priority = "High"
            })
        };

        builder.Services.AddSingleton<IJiraService>(fakeService);
        builder.Services.AddSingleton<JiraTools>();

        builder.Services.AddMcpServer()
            .WithStreamServerTransport(inPipe.Reader.AsStream(), outPipe.Writer.AsStream())
            .WithTools<JiraTools>();

        var app = builder.Build();
        var cts = new CancellationTokenSource();
        _ = app.RunAsync(cts.Token);

        var reader = new StreamReader(outPipe.Reader.AsStream());

        var line1 = await reader.ReadLineAsync();
        var line2 = await reader.ReadLineAsync();

        cts.Cancel();

        Assert.NotNull(line1);
        Assert.NotNull(line2);

        var allLines = line1 + "\n" + line2;
        Assert.Contains("PROJ-505", allLines);
        Assert.Contains("Integration Test Issue", allLines);
        Assert.Contains("In Review", allLines);
    }
}