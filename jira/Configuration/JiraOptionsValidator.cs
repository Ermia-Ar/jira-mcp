using Microsoft.Extensions.Options;

namespace JiraMcpServer.Configuration;

/// <summary>
/// Validates JiraOptions configuration without exposing sensitive credentials in error messages.
/// </summary>
public sealed class JiraOptionsValidator : IValidateOptions<JiraOptions>
{
    public ValidateOptionsResult Validate(string? name, JiraOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Url))
        {
            failures.Add("Jira URL is required. Set JIRA_URL environment variable or Jira:Url configuration.");
        }
        else if (!Uri.TryCreate(options.Url, UriKind.Absolute, out var uri) ||
                 (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            failures.Add("Jira URL must be a valid absolute HTTP or HTTPS URL (e.g. 'https://jira.ex.com').");
        }

        if (string.IsNullOrWhiteSpace(options.ApiToken))
        {
            failures.Add(
                "Jira API token is required. Set JIRA_API_TOKEN environment variable or Jira:ApiToken configuration.");
        }

        if (options.TimeoutSeconds <= 0 || options.TimeoutSeconds > 300)
        {
            failures.Add("Jira timeout must be between 1 and 300 seconds.");
        }

        if (options.MaxResultsLimit <= 0 || options.MaxResultsLimit > 500)
        {
            failures.Add("Jira MaxResultsLimit must be between 1 and 500.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}