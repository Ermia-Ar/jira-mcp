using JiraMcpServer.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JiraMcpServer.Tests.Configuration;

public class JiraOptionsTests
{
    [Fact]
    public void Validator_WithValidOptions_ReturnsSuccess()
    {
        var options = new JiraOptions
        {
            Url = "https://jira.ex.com",
            ApiToken = "NTg5DIOMOIFISsrLc1+SIONS:ONFSNDFINSIFN",
            TimeoutSeconds = 30,
            MaxResultsLimit = 100
        };

        var validator = new JiraOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validator_WithMissingUrl_Fails(string? url)
    {
        var options = new JiraOptions
        {
            Url = url!,
            ApiToken = "NTg5DIOMOIFISsrLc1+SIONS:ONFSNDFINSIFN"
        };

        var validator = new JiraOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, f => f.Contains("Jira URL is required"));
    }

    [Theory]
    [InlineData("not-a-valid-url")]
    [InlineData("ftp://jira.mamrp.com")]
    public void Validator_WithInvalidUrlFormat_Fails(string url)
    {
        var options = new JiraOptions
        {
            Url = url,
            ApiToken = "NTg5DIOMOIFISsrLc1+SIONS:ONFSNDFINSIFN"
        };

        var validator = new JiraOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, f => f.Contains("must be a valid absolute HTTP or HTTPS URL"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validator_WithMissingApiToken_Fails(string? token)
    {
        var options = new JiraOptions
        {
            Url = "https://jira.ex.com",
            ApiToken = token!
        };

        var validator = new JiraOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, f => f.Contains("Jira API token is required"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    [InlineData(500)]
    public void Validator_WithInvalidTimeout_Fails(int timeout)
    {
        var options = new JiraOptions
        {
            Url = "https://jira.ex.com",
            ApiToken = "NTg5DIOMOIFISsrLc1+SIONS:ONFSNDFINSIFN",
            TimeoutSeconds = timeout
        };

        var validator = new JiraOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, f => f.Contains("timeout must be between 1 and 300 seconds"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1000)]
    public void Validator_WithInvalidMaxResultsLimit_Fails(int maxResults)
    {
        var options = new JiraOptions
        {
            Url = "https://jira.ex.com",
            ApiToken = "NTg5DIOMOIFISsrLc1+SIONS:ONFSNDFINSIFN",
            MaxResultsLimit = maxResults
        };

        var validator = new JiraOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures, f => f.Contains("MaxResultsLimit must be between 1 and 500"));
    }

    [Fact]
    public void ConfigurationBinding_FromFlatEnvironmentVariables_BindsCorrectly()
    {
        var inMemorySettings = new Dictionary<string, string?>
        {
            ["JIRA_URL"] = "https://jira.ex.com",
            ["JIRA_API_TOKEN"] = "token_abc123",
            ["JIRA_TIMEOUT_SECONDS"] = "45",
            ["JIRA_MAX_RESULTS_LIMIT"] = "50"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        var services = new ServiceCollection();
        services.AddJiraConfiguration(configuration);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<JiraOptions>>().Value;

        Assert.Equal("https://jira.ex.com", options.Url);
        Assert.Equal("token_abc123", options.ApiToken);
        Assert.Equal(45, options.TimeoutSeconds);
        Assert.Equal(50, options.MaxResultsLimit);
    }

    [Fact]
    public void ConfigurationBinding_FromNestedSection_BindsCorrectly()
    {
        var inMemorySettings = new Dictionary<string, string?>
        {
            ["Jira:Url"] = "https://jira.ex.com",
            ["Jira:ApiToken"] = "section_token_xyz"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        var services = new ServiceCollection();
        services.AddJiraConfiguration(configuration);

        var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<JiraOptions>>().Value;

        Assert.Equal("https://jira.ex.com", options.Url);
        Assert.Equal("section_token_xyz", options.ApiToken);
    }
}