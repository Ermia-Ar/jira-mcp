using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JiraMcpServer.Configuration;

public static class ConfigurationExtensions
{
    /// <summary>
    /// Configures and validates JiraOptions from configuration and environment variables.
    /// Supports both standard nested keys (Jira:Url, Jira:ApiToken)
    /// and flat environment variables (JIRA_URL, JIRA_API_TOKEN).
    /// </summary>
    public static IServiceCollection AddJiraConfiguration(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<JiraOptions>()
            .Configure(options =>
            {
                // First bind from configuration section if available
                configuration.GetSection(JiraOptions.SectionName).Bind(options);

                // Then check direct / flat environment variables or configuration keys (taking precedence if set)
                var envUrl = configuration["JIRA_URL"] ?? configuration["JIRA_BASE_URL"];
                if (!string.IsNullOrWhiteSpace(envUrl))
                {
                    options.Url = envUrl.Trim();
                }

                var envToken = configuration["JIRA_API_TOKEN"] ??
                               configuration["JIRA_TOKEN"] ?? configuration["JIRA_PAT"];
                if (!string.IsNullOrWhiteSpace(envToken))
                {
                    options.ApiToken = envToken.Trim();
                }

                var envTimeout = configuration["JIRA_TIMEOUT_SECONDS"];
                if (!string.IsNullOrWhiteSpace(envTimeout) && int.TryParse(envTimeout, out var timeout))
                {
                    options.TimeoutSeconds = timeout;
                }

                var envMaxResults = configuration["JIRA_MAX_RESULTS_LIMIT"];
                if (!string.IsNullOrWhiteSpace(envMaxResults) && int.TryParse(envMaxResults, out var maxResults))
                {
                    options.MaxResultsLimit = maxResults;
                }
            })
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<JiraOptions>, JiraOptionsValidator>();

        return services;
    }
}