using Jira.Api;
using Jira.Api.Exceptions;
using Jira.Api.Models;
using JiraMcpServer.Configuration;
using JiraMcpServer.Jira.Exceptions;
using JiraMcpServer.Jira.Models;
using JiraMcpServer.Jira.Utilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using JiraAppUser = JiraMcpServer.Jira.Models.JiraUser;

namespace JiraMcpServer.Jira;

/// <summary>
/// Jira service implementation powered by Jira.Api NuGet package.
/// </summary>
public sealed class JiraService : IJiraService
{
    private readonly JiraClient _jiraClient;
    private readonly JiraOptions _options;
    private readonly ILogger<JiraService> _logger;

    public JiraService(
        JiraClient jiraClient,
        IOptions<JiraOptions> options,
        ILogger<JiraService> logger)
    {
        _jiraClient = jiraClient ?? throw new ArgumentNullException(nameof(jiraClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<JiraIssue> GetIssueAsync(string issueKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issueKey))
        {
            throw new JiraValidationException("Issue key cannot be empty.");
        }

        var normalizedKey = issueKey.Trim().ToUpperInvariant();
        _logger.LogInformation("Fetching Jira issue {IssueKey}", normalizedKey);

        try
        {
            var issue = await _jiraClient.Issues.GetIssueAsync(normalizedKey, cancellationToken);
            if (issue == null)
            {
                throw JiraNotFoundException.ForIssue(normalizedKey);
            }

            return MapIssue(issue, normalizedKey);
        }
        catch (ResourceNotFoundException ex)
        {
            _logger.LogWarning("Jira issue {IssueKey} not found: {Message}", normalizedKey, ex.Message);
            throw JiraNotFoundException.ForIssue(normalizedKey);
        }
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            _logger.LogError(ex, "Jira authentication error for issue {IssueKey}", normalizedKey);
            throw new JiraAuthenticationException(ex.Message);
        }
        catch (Exception ex) when (ex is not JiraException)
        {
            _logger.LogError(ex, "Error fetching Jira issue {IssueKey}", normalizedKey);
            throw MapException(ex, "Issue", normalizedKey);
        }
    }

    public async Task<JiraSearchResult> SearchIssuesAsync(string jql, int maxResults = 20, int startAt = 0,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jql))
        {
            throw new JiraValidationException("JQL query string cannot be empty.");
        }

        var trimmedJql = jql.Trim();
        var boundedMax = Math.Clamp(maxResults, 1, _options.MaxResultsLimit);
        var boundedStart = Math.Max(0, startAt);

        _logger.LogInformation("Searching Jira using JQL: {Jql} (startAt={StartAt}, maxResults={MaxResults})",
            trimmedJql, boundedStart, boundedMax);

        try
        {
            var pagedResult =
                await _jiraClient.Issues.GetIssuesFromJqlAsync(trimmedJql, boundedStart, boundedMax, cancellationToken);

            var summaries = pagedResult.Select(issue => new JiraIssueSummary
            {
                Key = issue.Key.Value,
                Summary = issue.Summary ?? string.Empty,
                Status = issue.Status?.Name ?? string.Empty,
                Priority = issue.Priority?.Name,
                IssueType = issue.Type?.Name,
                Assignee = issue.AssigneeUser?.DisplayName ?? issue.Assignee,
                Reporter = issue.ReporterUser?.DisplayName ?? issue.Reporter,
                Created = issue.Created,
                Updated = issue.Updated,
                DueDate = issue.DueDate.HasValue ? DateOnly.FromDateTime(issue.DueDate.Value) : null,
                Url = !string.IsNullOrWhiteSpace(_options.Url)
                    ? $"{_options.Url.TrimEnd('/')}/browse/{issue.Key.Value}"
                    : null
            }).ToList();

            return new JiraSearchResult
            {
                StartAt = pagedResult.StartAt,
                MaxResults = pagedResult.ItemsPerPage,
                Total = pagedResult.TotalItems,
                Issues = summaries
            };
        }
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            _logger.LogError(ex, "Jira authentication error during search");
            throw new JiraAuthenticationException(ex.Message);
        }
        catch (Exception ex) when (ex is not JiraException)
        {
            _logger.LogError(ex, "Error searching Jira with JQL: {Jql}", trimmedJql);
            throw MapException(ex, "Search", trimmedJql);
        }
    }

    public async Task<IReadOnlyList<JiraComment>> GetIssueCommentsAsync(string issueKey, int maxResults = 50,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issueKey))
        {
            throw new JiraValidationException("Issue key cannot be empty.");
        }

        var normalizedKey = issueKey.Trim().ToUpperInvariant();
        var boundedMax = Math.Clamp(maxResults, 1, 100);

        _logger.LogInformation("Fetching comments for Jira issue {IssueKey} (maxResults={MaxResults})", normalizedKey,
            boundedMax);

        try
        {
            var pagedComments =
                await _jiraClient.Issues.GetPagedCommentsAsync(normalizedKey, 0, boundedMax, cancellationToken);

            return pagedComments.Select(c => new JiraComment
            {
                Id = c.Id ?? string.Empty,
                Author = c.AuthorUser != null
                    ? new JiraAppUser
                    {
                        AccountId = c.AuthorUser.AccountId ?? c.AuthorUser.Key,
                        DisplayName = c.AuthorUser.DisplayName ?? c.Author,
                        EmailAddress = c.AuthorUser.Email,
                        Active = c.AuthorUser.Active
                    }
                    : (string.IsNullOrWhiteSpace(c.Author) ? null : new JiraAppUser { DisplayName = c.Author }),
                UpdateAuthor = c.UpdateAuthorUser != null
                    ? new JiraAppUser
                    {
                        AccountId = c.UpdateAuthorUser.AccountId ?? c.UpdateAuthorUser.Key,
                        DisplayName = c.UpdateAuthorUser.DisplayName ?? c.UpdateAuthor,
                        EmailAddress = c.UpdateAuthorUser.Email,
                        Active = c.UpdateAuthorUser.Active
                    }
                    : (string.IsNullOrWhiteSpace(c.UpdateAuthor)
                        ? null
                        : new JiraAppUser { DisplayName = c.UpdateAuthor }),
                Created = c.CreatedDate ?? DateTimeOffset.UtcNow,
                Updated = c.UpdatedDate,
                Body = AdfToMarkdownConverter.Convert(c.Body ?? string.Empty),
                IsPublic = c.Visibility == null
            }).ToList();
        }
        catch (ResourceNotFoundException ex)
        {
            _logger.LogWarning("Jira issue {IssueKey} comments not found: {Message}", normalizedKey, ex.Message);
            throw JiraNotFoundException.ForIssue(normalizedKey);
        }
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            _logger.LogError(ex, "Jira authentication error fetching comments for {IssueKey}", normalizedKey);
            throw new JiraAuthenticationException(ex.Message);
        }
        catch (Exception ex) when (ex is not JiraException)
        {
            _logger.LogError(ex, "Error fetching comments for Jira issue {IssueKey}", normalizedKey);
            throw MapException(ex, "Issue", normalizedKey);
        }
    }

    public async Task<JiraProject> GetProjectAsync(string projectKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(projectKey))
        {
            throw new JiraValidationException("Project key cannot be empty.");
        }

        var normalizedKey = projectKey.Trim().ToUpperInvariant();
        _logger.LogInformation("Fetching Jira project {ProjectKey}", normalizedKey);

        try
        {
            var project = await _jiraClient.Projects.GetProjectAsync(normalizedKey, cancellationToken);
            if (project == null)
            {
                throw JiraNotFoundException.ForProject(normalizedKey);
            }

            return new JiraProject
            {
                Key = project.Key ?? normalizedKey,
                Id = project.Id,
                Name = project.Name ?? string.Empty,
                Description = null,
                Lead = project.LeadUser != null
                    ? new JiraAppUser
                    {
                        AccountId = project.LeadUser.AccountId ?? project.LeadUser.Key,
                        DisplayName = project.LeadUser.DisplayName ?? project.Lead,
                        EmailAddress = project.LeadUser.Email,
                        Active = project.LeadUser.Active
                    }
                    : (string.IsNullOrWhiteSpace(project.Lead) ? null : new JiraAppUser { DisplayName = project.Lead }),
                ProjectTypeKey = null,
                ProjectCategory = project.Category?.Name,
                Url = !string.IsNullOrWhiteSpace(_options.Url)
                    ? $"{_options.Url.TrimEnd('/')}/browse/{project.Key}"
                    : project.Url
            };
        }
        catch (ResourceNotFoundException ex)
        {
            _logger.LogWarning("Jira project {ProjectKey} not found: {Message}", normalizedKey, ex.Message);
            throw JiraNotFoundException.ForProject(normalizedKey);
        }
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            _logger.LogError(ex, "Jira authentication error fetching project {ProjectKey}", normalizedKey);
            throw new JiraAuthenticationException(ex.Message);
        }
        catch (Exception ex) when (ex is not JiraException)
        {
            _logger.LogError(ex, "Error fetching Jira project {ProjectKey}", normalizedKey);
            throw MapException(ex, "Project", normalizedKey);
        }
    }

    public async Task<IReadOnlyList<JiraWorklog>> GetIssueWorklogsAsync(string issueKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issueKey))
        {
            throw new JiraValidationException("Issue key cannot be empty.");
        }

        var normalizedKey = issueKey.Trim().ToUpperInvariant();
        _logger.LogInformation("Fetching worklogs for Jira issue {IssueKey}", normalizedKey);

        try
        {
            var worklogs = await _jiraClient.Issues.GetWorklogsAsync(normalizedKey, cancellationToken);

            return worklogs.Select(w => new JiraWorklog
            {
                Id = w.Id ?? string.Empty,
                Author = w.AuthorUser != null
                    ? new JiraAppUser
                    {
                        AccountId = w.AuthorUser.AccountId ?? w.AuthorUser.Key,
                        DisplayName = w.AuthorUser.DisplayName ?? w.Author,
                        EmailAddress = w.AuthorUser.Email,
                        Active = w.AuthorUser.Active
                    }
                    : (string.IsNullOrWhiteSpace(w.Author) ? null : new JiraAppUser { DisplayName = w.Author }),
                TimeSpent = w.TimeSpent,
                TimeSpentSeconds = (int)w.TimeSpentInSeconds,
                Started = w.StartDate ?? DateTimeOffset.UtcNow,
                Created = w.CreateDate ?? DateTimeOffset.UtcNow,
                Updated = w.UpdateDate,
                Comment = AdfToMarkdownConverter.Convert(w.Comment ?? string.Empty)
            }).ToList();
        }
        catch (ResourceNotFoundException ex)
        {
            _logger.LogWarning("Jira issue {IssueKey} worklogs not found: {Message}", normalizedKey, ex.Message);
            throw JiraNotFoundException.ForIssue(normalizedKey);
        }
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            _logger.LogError(ex, "Jira authentication error fetching worklogs for {IssueKey}", normalizedKey);
            throw new JiraAuthenticationException(ex.Message);
        }
        catch (Exception ex) when (ex is not JiraException)
        {
            _logger.LogError(ex, "Error fetching worklogs for Jira issue {IssueKey}", normalizedKey);
            throw MapException(ex, "Issue", normalizedKey);
        }
    }

    public async Task<IReadOnlyList<JiraTransition>> GetIssueTransitionsAsync(string issueKey,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(issueKey))
        {
            throw new JiraValidationException("Issue key cannot be empty.");
        }

        var normalizedKey = issueKey.Trim().ToUpperInvariant();
        _logger.LogInformation("Fetching transitions for Jira issue {IssueKey}", normalizedKey);

        try
        {
            var transitions = await _jiraClient.Issues.GetActionsAsync(normalizedKey, cancellationToken);

            return transitions.Select(t => new JiraTransition
            {
                Id = t.Id ?? string.Empty,
                Name = t.Name ?? string.Empty,
                ToStatus = t.To?.Name,
                ToStatusCategory = null,
                HasScreen = t.HasScreen,
                IsGlobal = t.IsGlobal
            }).ToList();
        }
        catch (ResourceNotFoundException ex)
        {
            _logger.LogWarning("Jira issue {IssueKey} transitions not found: {Message}", normalizedKey, ex.Message);
            throw JiraNotFoundException.ForIssue(normalizedKey);
        }
        catch (System.Security.Authentication.AuthenticationException ex)
        {
            _logger.LogError(ex, "Jira authentication error fetching transitions for {IssueKey}", normalizedKey);
            throw new JiraAuthenticationException(ex.Message);
        }
        catch (Exception ex) when (ex is not JiraException)
        {
            _logger.LogError(ex, "Error fetching transitions for Jira issue {IssueKey}", normalizedKey);
            throw MapException(ex, "Issue", normalizedKey);
        }
    }

    private JiraIssue MapIssue(Issue issue, string requestedKey)
    {
        var key = issue.Key.Value ?? requestedKey;

        JiraAppUser? assignee = null;
        if (issue.AssigneeUser != null)
        {
            assignee = new JiraAppUser
            {
                AccountId = issue.AssigneeUser.AccountId ?? issue.AssigneeUser.Key,
                DisplayName = issue.AssigneeUser.DisplayName ?? issue.Assignee,
                EmailAddress = issue.AssigneeUser.Email,
                Active = issue.AssigneeUser.Active
            };
        }
        else if (!string.IsNullOrWhiteSpace(issue.Assignee))
        {
            assignee = new JiraAppUser { DisplayName = issue.Assignee };
        }

        JiraAppUser? reporter = null;
        if (issue.ReporterUser != null)
        {
            reporter = new JiraAppUser
            {
                AccountId = issue.ReporterUser.AccountId ?? issue.ReporterUser.Key,
                DisplayName = issue.ReporterUser.DisplayName ?? issue.Reporter,
                EmailAddress = issue.ReporterUser.Email,
                Active = issue.ReporterUser.Active
            };
        }
        else if (!string.IsNullOrWhiteSpace(issue.Reporter))
        {
            reporter = new JiraAppUser { DisplayName = issue.Reporter };
        }

        JiraProjectRef? project = null;
        if (!string.IsNullOrWhiteSpace(issue.Project))
        {
            project = new JiraProjectRef
            {
                Key = issue.Project,
                Name = issue.Project
            };
        }

        JiraParentRef? parent = null;
        if (!string.IsNullOrWhiteSpace(issue.ParentIssueKey))
        {
            parent = new JiraParentRef
            {
                Key = issue.ParentIssueKey
            };
        }

        JiraTimeTracking? timeTracking = null;
        if (issue.TimeTrackingData != null)
        {
            timeTracking = new JiraTimeTracking
            {
                OriginalEstimate = issue.TimeTrackingData.OriginalEstimate,
                OriginalEstimateSeconds = (int?)issue.TimeTrackingData.OriginalEstimateInSeconds,
                RemainingEstimate = issue.TimeTrackingData.RemainingEstimate,
                RemainingEstimateSeconds = (int?)issue.TimeTrackingData.RemainingEstimateInSeconds,
                TimeSpent = issue.TimeTrackingData.TimeSpent,
                TimeSpentSeconds = (int?)issue.TimeTrackingData.TimeSpentInSeconds
            };
        }

        double? storyPoints = null;
        Dictionary<string, object?>? customFields = null;

        if (issue.CustomFields != null && issue.CustomFields.Count > 0)
        {
            customFields = new Dictionary<string, object?>();
            foreach (var cf in issue.CustomFields)
            {
                if (cf != null)
                {
                    var customFieldName = cf.Name ?? cf.Id ?? "CustomField";
                    customFields[customFieldName] = cf.Values;

                    if (storyPoints == null &&
                        (cf.Name?.Contains("Story Point", StringComparison.OrdinalIgnoreCase) == true ||
                         cf.Id?.Contains("10016") == true))
                    {
                        if (cf.Values != null && cf.Values.Length > 0 && double.TryParse(cf.Values[0], out var sp))
                        {
                            storyPoints = sp;
                        }
                    }
                }
            }
        }

        var issueUrl = !string.IsNullOrWhiteSpace(_options.Url)
            ? $"{_options.Url.TrimEnd('/')}/browse/{key}"
            : null;

        return new JiraIssue
        {
            Key = key,
            Id = issue.JiraIdentifier,
            Summary = issue.Summary ?? string.Empty,
            Description = AdfToMarkdownConverter.Convert(issue.Description ?? string.Empty),
            Status = issue.Status?.Name ?? string.Empty,
            StatusCategory = null,
            Priority = issue.Priority?.Name,
            IssueType = issue.Type?.Name,
            Assignee = assignee,
            Reporter = reporter,
            Creator = null,
            Project = project,
            Labels = issue.Labels?.Select(l => l?.ToString() ?? string.Empty).Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList() ?? [],
            Components = issue.Components?.Select(c => c.Name).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!)
                .ToList() ?? [],
            Created = issue.Created,
            Updated = issue.Updated,
            DueDate = issue.DueDate.HasValue ? DateOnly.FromDateTime(issue.DueDate.Value) : null,
            Resolution = issue.Resolution?.Name,
            ResolutionDate = issue.ResolutionDate,
            FixVersions = issue.FixVersions?.Select(v => v.Name).Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!).ToList() ?? [],
            AffectedVersions = issue.AffectsVersions?.Select(v => v.Name).Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s!).ToList() ?? [],
            Parent = parent,
            Epic = null,
            StoryPoints = storyPoints,
            TimeTracking = timeTracking,
            Url = issueUrl,
            CustomFields = customFields
        };
    }

    private static JiraException MapException(Exception ex, string resourceType, string resourceKey)
    {
        var msg = ex.Message;
        if (msg.Contains("401") || msg.Contains("Unauthorized") || msg.Contains("Login Required"))
        {
            return new JiraAuthenticationException("Jira authentication failed. Verify JIRA_API_TOKEN is valid.");
        }

        if (msg.Contains("403") || msg.Contains("Forbidden") || msg.Contains("permission"))
        {
            return new JiraForbiddenException(msg);
        }

        if (msg.Contains("404") || msg.Contains("NotFound") || msg.Contains("does not exist"))
        {
            return new JiraNotFoundException($"Jira {resourceType} '{resourceKey}' was not found.", resourceType,
                resourceKey);
        }

        if (msg.Contains("429") || msg.Contains("Too Many Requests"))
        {
            return new JiraRateLimitException();
        }

        return new JiraException(msg, ex);
    }
}