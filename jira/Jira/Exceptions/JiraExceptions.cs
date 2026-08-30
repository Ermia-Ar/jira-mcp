namespace JiraMcpServer.Jira.Exceptions;

/// <summary>
/// Base exception for Jira-related operations.
/// </summary>
public class JiraException : Exception
{
    public JiraException(string message) : base(message)
    {
    }

    public JiraException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Exception thrown when Jira authentication fails (401 Unauthorized).
/// </summary>
public sealed class JiraAuthenticationException : JiraException
{
    public JiraAuthenticationException(string? customMessage = null)
        : base(customMessage ?? "Jira authentication failed. Verify JIRA_API_TOKEN is valid.")
    {
    }
}

/// <summary>
/// Exception thrown when the user is forbidden from accessing a Jira resource (403 Forbidden).
/// </summary>
public sealed class JiraForbiddenException : JiraException
{
    public JiraForbiddenException(string? customMessage = null)
        : base(customMessage ??
               "Access forbidden. The authenticated Jira token does not have permission to access this resource or perform this action.")
    {
    }
}

/// <summary>
/// Exception thrown when a requested Jira resource (issue, project, comment, etc.) is not found (404 Not Found).
/// </summary>
public sealed class JiraNotFoundException : JiraException
{
    public string? ResourceType { get; }
    public string? ResourceKey { get; }

    public JiraNotFoundException(string message, string? resourceType = null, string? resourceKey = null)
        : base(message)
    {
        ResourceType = resourceType;
        ResourceKey = resourceKey;
    }

    public static JiraNotFoundException ForIssue(string issueKey) =>
        new($"Jira issue '{issueKey}' was not found.", "Issue", issueKey);

    public static JiraNotFoundException ForProject(string projectKey) =>
        new($"Jira project '{projectKey}' was not found.", "Project", projectKey);

    public static JiraNotFoundException ForResource(string resourceName, string key) =>
        new($"Jira {resourceName} '{key}' was not found.", resourceName, key);
}

/// <summary>
/// Exception thrown when Jira rate limits the client (429 Too Many Requests).
/// </summary>
public sealed class JiraRateLimitException : JiraException
{
    public TimeSpan? RetryAfter { get; }

    public JiraRateLimitException(TimeSpan? retryAfter = null, string? customMessage = null)
        : base(customMessage ?? (retryAfter.HasValue
            ? $"Jira rate limit exceeded (429 Too Many Requests). Please retry after {retryAfter.Value.TotalSeconds:F0} seconds."
            : "Jira rate limit exceeded (429 Too Many Requests). Please retry after a brief delay."))
    {
        RetryAfter = retryAfter;
    }
}

/// <summary>
/// Exception thrown when request parameters or JQL syntax are invalid (400 Bad Request or client-side validation).
/// </summary>
public sealed class JiraValidationException : JiraException
{
    public JiraValidationException(string message) : base(message)
    {
    }
}