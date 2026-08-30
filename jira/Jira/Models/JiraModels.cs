using System.Text.Json.Serialization;

namespace JiraMcpServer.Jira.Models;

/// <summary>
/// Representation of a Jira user (assignee, reporter, creator, lead, author).
/// </summary>
public sealed record JiraUser
{
    public string? AccountId { get; init; }
    public string? DisplayName { get; init; }
    public string? EmailAddress { get; init; }
    public bool? Active { get; init; }

    public override string ToString() => DisplayName ?? EmailAddress ?? AccountId ?? "Unassigned";
}

/// <summary>
/// Status of a Jira issue.
/// </summary>
public sealed record JiraStatus
{
    public string? Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string? Category { get; init; }
}

/// <summary>
/// Project summary reference.
/// </summary>
public sealed record JiraProjectRef
{
    public string? Id { get; init; }
    public string Key { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
}

/// <summary>
/// Parent issue reference.
/// </summary>
public sealed record JiraParentRef
{
    public string? Id { get; init; }
    public string Key { get; init; } = string.Empty;
    public string? Summary { get; init; }
    public string? IssueType { get; init; }
    public string? Status { get; init; }
}

/// <summary>
/// Epic information if available.
/// </summary>
public sealed record JiraEpicInfo
{
    public string? Key { get; init; }
    public string? Name { get; init; }
    public string? Summary { get; init; }
}

/// <summary>
/// Time tracking details for an issue.
/// </summary>
public sealed record JiraTimeTracking
{
    public string? OriginalEstimate { get; init; }
    public int? OriginalEstimateSeconds { get; init; }
    public string? RemainingEstimate { get; init; }
    public int? RemainingEstimateSeconds { get; init; }
    public string? TimeSpent { get; init; }
    public int? TimeSpentSeconds { get; init; }
}

/// <summary>
/// Detailed representation of a Jira issue.
/// </summary>
public sealed record JiraIssue
{
    public required string Key { get; init; }
    public string? Id { get; init; }
    public string Summary { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? StatusCategory { get; init; }
    public string? Priority { get; init; }
    public string? IssueType { get; init; }
    public JiraUser? Assignee { get; init; }
    public JiraUser? Reporter { get; init; }
    public JiraUser? Creator { get; init; }
    public JiraProjectRef? Project { get; init; }
    public IReadOnlyList<string> Labels { get; init; } = [];
    public IReadOnlyList<string> Components { get; init; } = [];
    public DateTimeOffset? Created { get; init; }
    public DateTimeOffset? Updated { get; init; }
    public DateOnly? DueDate { get; init; }
    public string? Resolution { get; init; }
    public DateTimeOffset? ResolutionDate { get; init; }
    public IReadOnlyList<string> FixVersions { get; init; } = [];
    public IReadOnlyList<string> AffectedVersions { get; init; } = [];
    public JiraParentRef? Parent { get; init; }
    public JiraEpicInfo? Epic { get; init; }
    public double? StoryPoints { get; init; }
    public JiraTimeTracking? TimeTracking { get; init; }
    public string? Url { get; init; }
    public IReadOnlyDictionary<string, object?>? CustomFields { get; init; }
}

/// <summary>
/// Concise summary of a Jira issue, typically returned from search queries.
/// </summary>
public sealed record JiraIssueSummary
{
    public required string Key { get; init; }
    public string Summary { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Priority { get; init; }
    public string? IssueType { get; init; }
    public string? Assignee { get; init; }
    public string? Reporter { get; init; }
    public DateTimeOffset? Created { get; init; }
    public DateTimeOffset? Updated { get; init; }
    public DateOnly? DueDate { get; init; }
    public string? Url { get; init; }
}

/// <summary>
/// Search result containing a list of matching issues and pagination metadata.
/// </summary>
public sealed record JiraSearchResult
{
    public int StartAt { get; init; }
    public int MaxResults { get; init; }
    public int Total { get; init; }
    public IReadOnlyList<JiraIssueSummary> Issues { get; init; } = [];
}

/// <summary>
/// Jira issue comment.
/// </summary>
public sealed record JiraComment
{
    public required string Id { get; init; }
    public JiraUser? Author { get; init; }
    public JiraUser? UpdateAuthor { get; init; }
    public DateTimeOffset Created { get; init; }
    public DateTimeOffset? Updated { get; init; }
    public string Body { get; init; } = string.Empty;
    public bool IsPublic { get; init; } = true;
}

/// <summary>
/// Detailed project information.
/// </summary>
public sealed record JiraProject
{
    public required string Key { get; init; }
    public string? Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public JiraUser? Lead { get; init; }
    public string? ProjectTypeKey { get; init; }
    public string? ProjectCategory { get; init; }
    public string? Url { get; init; }
}

/// <summary>
/// Jira issue worklog entry.
/// </summary>
public sealed record JiraWorklog
{
    public required string Id { get; init; }
    public JiraUser? Author { get; init; }
    public JiraUser? UpdateAuthor { get; init; }
    public string? TimeSpent { get; init; }
    public int TimeSpentSeconds { get; init; }
    public DateTimeOffset Started { get; init; }
    public DateTimeOffset Created { get; init; }
    public DateTimeOffset? Updated { get; init; }
    public string? Comment { get; init; }
}

/// <summary>
/// Available workflow transition for a Jira issue.
/// </summary>
public sealed record JiraTransition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? ToStatus { get; init; }
    public string? ToStatusCategory { get; init; }
    public bool HasScreen { get; init; }
    public bool IsGlobal { get; init; }
}
