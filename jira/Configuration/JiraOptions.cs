namespace JiraMcpServer.Configuration;

/// <summary>
/// Strongly-typed configuration options for connecting to a Jira instance.
/// </summary>
public sealed class JiraOptions
{
    public const string SectionName = "Jira";

    /// <summary>
    /// The base URL of the Jira instance (e.g. "https://jira.ex.com").
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// The Jira Personal Access Token (PAT).
    /// </summary>
    public string ApiToken { get; set; } = string.Empty;

    /// <summary>
    /// Maximum HTTP request timeout in seconds (default: 30 seconds).
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Maximum number of results allowed per search request (default: 100).
    /// </summary>
    public int MaxResultsLimit { get; set; } = 100;
}