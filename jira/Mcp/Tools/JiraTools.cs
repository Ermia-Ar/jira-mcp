using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using JiraMcpServer.Jira;
using JiraMcpServer.Jira.Exceptions;
using JiraMcpServer.Jira.Models;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace JiraMcpServer.Mcp.Tools;

/// <summary>
/// Model Context Protocol (MCP) tools for read-only Jira operations.
/// </summary>
[McpServerToolType]
public sealed class JiraTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IJiraService _jiraService;
    private readonly ILogger<JiraTools> _logger;

    public JiraTools(IJiraService jiraService, ILogger<JiraTools> logger)
    {
        _jiraService = jiraService ?? throw new ArgumentNullException(nameof(jiraService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Retrieve detailed information about a Jira issue/ticket using its issue key, such as PROJ-123 or SH-820.
    /// </summary>
    [McpServerTool(Name = "jira_get_issue", ReadOnly = true)]
    [Description(
        "Retrieve detailed information about a Jira issue/ticket using its issue key, such as SH-820 or PROJ-123. Use this when you need to understand the issue's summary, description, status, assignee, reporter, creator, priority, issue type, labels, components, dates, parent issue, epic, story points, time tracking, and other available metadata.")]
    public async Task<CallToolResult> GetIssueAsync(
        [Description("The Jira issue key (e.g. 'PROJ-123', 'SH-820') or issue ID.")]
        string issueKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issueKey))
        {
            return ErrorResult("Invalid input: issueKey cannot be empty or whitespace.");
        }

        try
        {
            var issue = await _jiraService.GetIssueAsync(issueKey, cancellationToken);
            var json = JsonSerializer.Serialize(issue, JsonOptions);
            return SuccessResult(json);
        }
        catch (JiraNotFoundException ex)
        {
            _logger.LogWarning("Jira issue not found: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraAuthenticationException ex)
        {
            _logger.LogError("Jira authentication failure: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraForbiddenException ex)
        {
            _logger.LogWarning("Jira forbidden error: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraRateLimitException ex)
        {
            _logger.LogWarning("Jira rate limit: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraException ex)
        {
            _logger.LogError(ex, "Jira operation failed for get_issue: {Message}", ex.Message);
            return ErrorResult($"Jira request failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in jira_get_issue for {IssueKey}", issueKey);
            return ErrorResult($"An unexpected error occurred while retrieving issue '{issueKey}': {ex.Message}");
        }
    }

    /// <summary>
    /// Search for Jira issues using Jira Query Language (JQL).
    /// </summary>
    [McpServerTool(Name = "jira_search_issues", ReadOnly = true)]
    [Description(
        "Search for Jira issues using Jira Query Language (JQL). Returns a concise list of matching issues with essential fields including key, summary, status, priority, issue type, assignee, reporter, and dates. Use this to find issues by project, status, assignee, text search, or custom JQL filters.")]
    public async Task<CallToolResult> SearchIssuesAsync(
        [Description("The JQL search string (e.g. 'project = SH AND status = \"In Progress\" ORDER BY updated DESC').")]
        string jql,
        [Description("Maximum number of issues to return (default: 20, max: 100).")]
        int maxResults = 20,
        [Description("Zero-based index of the first issue to return for pagination (default: 0).")]
        int startAt = 0,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jql))
        {
            return ErrorResult("Invalid input: JQL search query cannot be empty or whitespace.");
        }

        if (maxResults <= 0)
        {
            return ErrorResult("Invalid input: maxResults must be greater than 0.");
        }

        if (startAt < 0)
        {
            return ErrorResult("Invalid input: startAt must be greater than or equal to 0.");
        }

        try
        {
            var searchResult = await _jiraService.SearchIssuesAsync(jql, maxResults, startAt, cancellationToken);
            var json = JsonSerializer.Serialize(searchResult, JsonOptions);
            return SuccessResult(json);
        }
        catch (JiraValidationException ex)
        {
            _logger.LogWarning("Jira JQL validation error: {Message}", ex.Message);
            return ErrorResult($"Invalid JQL query: {ex.Message}");
        }
        catch (JiraAuthenticationException ex)
        {
            _logger.LogError("Jira authentication failure: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraForbiddenException ex)
        {
            _logger.LogWarning("Jira forbidden error: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraRateLimitException ex)
        {
            _logger.LogWarning("Jira rate limit: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraException ex)
        {
            _logger.LogError(ex, "Jira operation failed for search_issues: {Message}", ex.Message);
            return ErrorResult($"Jira search failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in jira_search_issues");
            return ErrorResult($"An unexpected error occurred while searching Jira issues: {ex.Message}");
        }
    }

    /// <summary>
    /// Retrieve comments for a specific Jira issue/ticket.
    /// </summary>
    [McpServerTool(Name = "jira_get_issue_comments", ReadOnly = true)]
    [Description(
        "Retrieve comments for a specific Jira issue/ticket using its issue key (e.g. 'SH-820'). Returns the list of comments with comment ID, author, creation date, updated date, and comment body rendered in readable markdown format.")]
    public async Task<CallToolResult> GetIssueCommentsAsync(
        [Description("The Jira issue key (e.g. 'PROJ-123', 'SH-820') or issue ID.")]
        string issueKey,
        [Description("Maximum number of comments to return (default: 50, max: 100).")]
        int maxResults = 50,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issueKey))
        {
            return ErrorResult("Invalid input: issueKey cannot be empty or whitespace.");
        }

        if (maxResults <= 0)
        {
            return ErrorResult("Invalid input: maxResults must be greater than 0.");
        }

        try
        {
            var comments = await _jiraService.GetIssueCommentsAsync(issueKey, maxResults, cancellationToken);
            var json = JsonSerializer.Serialize(comments, JsonOptions);
            return SuccessResult(json);
        }
        catch (JiraNotFoundException ex)
        {
            _logger.LogWarning("Jira comments not found: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraAuthenticationException ex)
        {
            _logger.LogError("Jira authentication failure: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraForbiddenException ex)
        {
            _logger.LogWarning("Jira forbidden error: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraRateLimitException ex)
        {
            _logger.LogWarning("Jira rate limit: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraException ex)
        {
            _logger.LogError(ex, "Jira operation failed for get_issue_comments: {Message}", ex.Message);
            return ErrorResult($"Jira request failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in jira_get_issue_comments for {IssueKey}", issueKey);
            return ErrorResult(
                $"An unexpected error occurred while retrieving comments for issue '{issueKey}': {ex.Message}");
        }
    }

    /// <summary>
    /// Retrieve details of a Jira project by its project key or ID.
    /// </summary>
    [McpServerTool(Name = "jira_get_project", ReadOnly = true)]
    [Description(
        "Retrieve details of a Jira project using its project key (e.g. 'SH', 'PROJ') or project ID. Returns project key, ID, name, description, project lead, project type, category, and URL.")]
    public async Task<CallToolResult> GetProjectAsync(
        [Description("The Jira project key (e.g. 'PROJ', 'SH') or project ID.")]
        string projectKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(projectKey))
        {
            return ErrorResult("Invalid input: projectKey cannot be empty or whitespace.");
        }

        try
        {
            var project = await _jiraService.GetProjectAsync(projectKey, cancellationToken);
            var json = JsonSerializer.Serialize(project, JsonOptions);
            return SuccessResult(json);
        }
        catch (JiraNotFoundException ex)
        {
            _logger.LogWarning("Jira project not found: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraAuthenticationException ex)
        {
            _logger.LogError("Jira authentication failure: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraForbiddenException ex)
        {
            _logger.LogWarning("Jira forbidden error: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraRateLimitException ex)
        {
            _logger.LogWarning("Jira rate limit: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraException ex)
        {
            _logger.LogError(ex, "Jira operation failed for get_project: {Message}", ex.Message);
            return ErrorResult($"Jira request failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in jira_get_project for {ProjectKey}", projectKey);
            return ErrorResult($"An unexpected error occurred while retrieving project '{projectKey}': {ex.Message}");
        }
    }

    /// <summary>
    /// Retrieve worklog entries for a specific Jira issue.
    /// </summary>
    [McpServerTool(Name = "jira_get_issue_worklogs", ReadOnly = true)]
    [Description(
        "Retrieve worklog entries (logged work and time tracking entries) for a specific Jira issue using its issue key (e.g. 'SH-820'). Returns worklog ID, author, time spent, time spent in seconds, start date/time, and description/comment.")]
    public async Task<CallToolResult> GetIssueWorklogsAsync(
        [Description("The Jira issue key (e.g. 'PROJ-123', 'SH-820') or issue ID.")]
        string issueKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issueKey))
        {
            return ErrorResult("Invalid input: issueKey cannot be empty or whitespace.");
        }

        try
        {
            var worklogs = await _jiraService.GetIssueWorklogsAsync(issueKey, cancellationToken);
            var json = JsonSerializer.Serialize(worklogs, JsonOptions);
            return SuccessResult(json);
        }
        catch (JiraNotFoundException ex)
        {
            _logger.LogWarning("Jira worklogs not found: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraAuthenticationException ex)
        {
            _logger.LogError("Jira authentication failure: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraForbiddenException ex)
        {
            _logger.LogWarning("Jira forbidden error: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraRateLimitException ex)
        {
            _logger.LogWarning("Jira rate limit: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraException ex)
        {
            _logger.LogError(ex, "Jira operation failed for get_issue_worklogs: {Message}", ex.Message);
            return ErrorResult($"Jira request failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in jira_get_issue_worklogs for {IssueKey}", issueKey);
            return ErrorResult(
                $"An unexpected error occurred while retrieving worklogs for issue '{issueKey}': {ex.Message}");
        }
    }

    /// <summary>
    /// Retrieve available workflow transitions for a Jira issue (read-only).
    /// </summary>
    [McpServerTool(Name = "jira_get_issue_transitions", ReadOnly = true)]
    [Description(
        "Retrieve available workflow transitions for a Jira issue (read-only) using its issue key (e.g. 'SH-820'). Returns transition IDs, transition names, and target status names to see what status transitions are possible.")]
    public async Task<CallToolResult> GetIssueTransitionsAsync(
        [Description("The Jira issue key (e.g. 'PROJ-123', 'SH-820') or issue ID.")]
        string issueKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issueKey))
        {
            return ErrorResult("Invalid input: issueKey cannot be empty or whitespace.");
        }

        try
        {
            var transitions = await _jiraService.GetIssueTransitionsAsync(issueKey, cancellationToken);
            var json = JsonSerializer.Serialize(transitions, JsonOptions);
            return SuccessResult(json);
        }
        catch (JiraNotFoundException ex)
        {
            _logger.LogWarning("Jira transitions not found: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraAuthenticationException ex)
        {
            _logger.LogError("Jira authentication failure: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraForbiddenException ex)
        {
            _logger.LogWarning("Jira forbidden error: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraRateLimitException ex)
        {
            _logger.LogWarning("Jira rate limit: {Message}", ex.Message);
            return ErrorResult(ex.Message);
        }
        catch (JiraException ex)
        {
            _logger.LogError(ex, "Jira operation failed for get_issue_transitions: {Message}", ex.Message);
            return ErrorResult($"Jira request failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error in jira_get_issue_transitions for {IssueKey}", issueKey);
            return ErrorResult(
                $"An unexpected error occurred while retrieving transitions for issue '{issueKey}': {ex.Message}");
        }
    }

    private static CallToolResult SuccessResult(string text)
    {
        return new CallToolResult
        {
            IsError = false,
            Content = new List<ContentBlock>
            {
                new TextContentBlock { Text = text }
            }
        };
    }

    private static CallToolResult ErrorResult(string errorMessage)
    {
        return new CallToolResult
        {
            IsError = true,
            Content = new List<ContentBlock>
            {
                new TextContentBlock { Text = errorMessage }
            }
        };
    }
}