using JiraMcpServer.Jira.Models;

namespace JiraMcpServer.Jira;

/// <summary>
/// Application-level Jira service abstraction.
/// Decouples MCP tools from Jira.Api and underlying communication details.
/// </summary>
public interface IJiraService
{
    /// <summary>
    /// Retrieves a single issue by its key (e.g. "SH-820", "PROJ-123") or ID.
    /// </summary>
    Task<JiraIssue> GetIssueAsync(string issueKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches for issues using Jira Query Language (JQL).
    /// </summary>
    Task<JiraSearchResult> SearchIssuesAsync(string jql, int maxResults = 20, int startAt = 0, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves comments for a specific issue.
    /// </summary>
    Task<IReadOnlyList<JiraComment>> GetIssueCommentsAsync(string issueKey, int maxResults = 50, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves project details by project key or ID.
    /// </summary>
    Task<JiraProject> GetProjectAsync(string projectKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves worklog entries for an issue.
    /// </summary>
    Task<IReadOnlyList<JiraWorklog>> GetIssueWorklogsAsync(string issueKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves available workflow transitions for an issue (read-only).
    /// </summary>
    Task<IReadOnlyList<JiraTransition>> GetIssueTransitionsAsync(string issueKey, CancellationToken cancellationToken = default);
}
