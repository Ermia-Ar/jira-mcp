using JiraMcpServer.Jira;
using JiraMcpServer.Jira.Exceptions;
using JiraMcpServer.Jira.Models;
using JiraMcpServer.Mcp.Tools;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;

namespace JiraMcpServer.Tests.Mcp;

public class FakeJiraService : IJiraService
{
    public Func<string, Task<JiraIssue>>? GetIssueHandler { get; set; }
    public Func<string, int, int, Task<JiraSearchResult>>? SearchIssuesHandler { get; set; }
    public Func<string, int, Task<IReadOnlyList<JiraComment>>>? GetCommentsHandler { get; set; }
    public Func<string, Task<JiraProject>>? GetProjectHandler { get; set; }
    public Func<string, Task<IReadOnlyList<JiraWorklog>>>? GetWorklogsHandler { get; set; }
    public Func<string, Task<IReadOnlyList<JiraTransition>>>? GetTransitionsHandler { get; set; }

    public Task<JiraIssue> GetIssueAsync(string issueKey, CancellationToken cancellationToken = default)
    {
        if (GetIssueHandler != null) return GetIssueHandler(issueKey);
        throw new NotImplementedException();
    }

    public Task<JiraSearchResult> SearchIssuesAsync(string jql, int maxResults = 20, int startAt = 0,
        CancellationToken cancellationToken = default)
    {
        if (SearchIssuesHandler != null) return SearchIssuesHandler(jql, maxResults, startAt);
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<JiraComment>> GetIssueCommentsAsync(string issueKey, int maxResults = 50,
        CancellationToken cancellationToken = default)
    {
        if (GetCommentsHandler != null) return GetCommentsHandler(issueKey, maxResults);
        throw new NotImplementedException();
    }

    public Task<JiraProject> GetProjectAsync(string projectKey, CancellationToken cancellationToken = default)
    {
        if (GetProjectHandler != null) return GetProjectHandler(projectKey);
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<JiraWorklog>> GetIssueWorklogsAsync(string issueKey,
        CancellationToken cancellationToken = default)
    {
        if (GetWorklogsHandler != null) return GetWorklogsHandler(issueKey);
        throw new NotImplementedException();
    }

    public Task<IReadOnlyList<JiraTransition>> GetIssueTransitionsAsync(string issueKey,
        CancellationToken cancellationToken = default)
    {
        if (GetTransitionsHandler != null) return GetTransitionsHandler(issueKey);
        throw new NotImplementedException();
    }
}

public class JiraToolsTests
{
    private readonly FakeJiraService _fakeService = new();
    private readonly JiraTools _tools;

    public JiraToolsTests()
    {
        _tools = new JiraTools(_fakeService, NullLogger<JiraTools>.Instance);
    }

    [Fact]
    public async Task GetIssueAsync_WithEmptyKey_ReturnsErrorResult()
    {
        var result = await _tools.GetIssueAsync("");

        Assert.True(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.Contains("issueKey cannot be empty", text?.Text);
    }

    [Fact]
    public async Task GetIssueAsync_Success_ReturnsJsonIssue()
    {
        _fakeService.GetIssueHandler = key => Task.FromResult(new JiraIssue
        {
            Key = key,
            Summary = "Test Summary",
            Status = "Open"
        });

        var result = await _tools.GetIssueAsync("PROJ-101");

        Assert.False(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.NotNull(text);
        Assert.Contains("PROJ-101", text.Text);
        Assert.Contains("Test Summary", text.Text);
        Assert.Contains("Open", text.Text);
    }

    [Fact]
    public async Task GetIssueAsync_NotFound_ReturnsFriendlyError()
    {
        _fakeService.GetIssueHandler = key => throw JiraNotFoundException.ForIssue(key);

        var result = await _tools.GetIssueAsync("PROJ-999");

        Assert.True(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.Contains("Jira issue 'PROJ-999' was not found", text?.Text);
    }

    [Fact]
    public async Task GetIssueAsync_Unauthorized_ReturnsAuthenticationError()
    {
        _fakeService.GetIssueHandler = key => throw new JiraAuthenticationException();

        var result = await _tools.GetIssueAsync("PROJ-101");

        Assert.True(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.Contains("Jira authentication failed", text?.Text);
    }

    [Fact]
    public async Task SearchIssuesAsync_WithEmptyJql_ReturnsErrorResult()
    {
        var result = await _tools.SearchIssuesAsync("");

        Assert.True(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.Contains("JQL search query cannot be empty", text?.Text);
    }

    [Fact]
    public async Task SearchIssuesAsync_WithInvalidMaxResults_ReturnsErrorResult()
    {
        var result = await _tools.SearchIssuesAsync("project = PROJ", maxResults: 0);

        Assert.True(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.Contains("maxResults must be greater than 0", text?.Text);
    }

    [Fact]
    public async Task SearchIssuesAsync_Success_ReturnsJsonSearchResult()
    {
        _fakeService.SearchIssuesHandler = (jql, max, start) => Task.FromResult(new JiraSearchResult
        {
            StartAt = start,
            MaxResults = max,
            Total = 1,
            Issues =
            [
                new JiraIssueSummary
                {
                    Key = "PROJ-101",
                    Summary = "Search Hit",
                    Status = "In Progress"
                }
            ]
        });

        var result = await _tools.SearchIssuesAsync("project = PROJ", 20, 0);

        Assert.False(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.NotNull(text);
        Assert.Contains("PROJ-101", text.Text);
        Assert.Contains("Search Hit", text.Text);
    }

    [Fact]
    public async Task GetIssueCommentsAsync_Success_ReturnsCommentsJson()
    {
        _fakeService.GetCommentsHandler = (key, max) => Task.FromResult<IReadOnlyList<JiraComment>>(
        [
            new JiraComment
            {
                Id = "1001",
                Body = "First comment body",
                Created = DateTimeOffset.UtcNow,
                Author = new JiraUser { DisplayName = "Alice" }
            }
        ]);

        var result = await _tools.GetIssueCommentsAsync("PROJ-101");

        Assert.False(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.NotNull(text);
        Assert.Contains("First comment body", text.Text);
        Assert.Contains("Alice", text.Text);
    }

    [Fact]
    public async Task GetProjectAsync_Success_ReturnsProjectJson()
    {
        _fakeService.GetProjectHandler = key => Task.FromResult(new JiraProject
        {
            Key = key,
            Name = "Project Alpha",
            Description = "Alpha project description"
        });

        var result = await _tools.GetProjectAsync("ALPHA");

        Assert.False(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.NotNull(text);
        Assert.Contains("ALPHA", text.Text);
        Assert.Contains("Project Alpha", text.Text);
    }

    [Fact]
    public async Task GetIssueWorklogsAsync_Success_ReturnsWorklogsJson()
    {
        _fakeService.GetWorklogsHandler = key => Task.FromResult<IReadOnlyList<JiraWorklog>>(
        [
            new JiraWorklog
            {
                Id = "5001",
                TimeSpent = "1h 30m",
                TimeSpentSeconds = 5400,
                Started = DateTimeOffset.UtcNow,
                Created = DateTimeOffset.UtcNow,
                Comment = "Worked on feature"
            }
        ]);

        var result = await _tools.GetIssueWorklogsAsync("PROJ-101");

        Assert.False(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.NotNull(text);
        Assert.Contains("5001", text.Text);
        Assert.Contains("1h 30m", text.Text);
    }

    [Fact]
    public async Task GetIssueTransitionsAsync_Success_ReturnsTransitionsJson()
    {
        _fakeService.GetTransitionsHandler = key => Task.FromResult<IReadOnlyList<JiraTransition>>(
        [
            new JiraTransition
            {
                Id = "31",
                Name = "Done",
                ToStatus = "Closed"
            }
        ]);

        var result = await _tools.GetIssueTransitionsAsync("PROJ-101");

        Assert.False(result.IsError);
        var text = Assert.Single(result.Content) as TextContentBlock;
        Assert.NotNull(text);
        Assert.Contains("31", text.Text);
        Assert.Contains("Done", text.Text);
        Assert.Contains("Closed", text.Text);
    }
}