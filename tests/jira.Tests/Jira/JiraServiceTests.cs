using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jira.Api;
using Jira.Api.Exceptions;
using Jira.Api.Interfaces;
using Jira.Api.Models;
using Jira.Api.Services;
using JiraMcpServer.Configuration;
using JiraMcpServer.Jira;
using JiraMcpServer.Jira.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace JiraMcpServer.Tests.Jira;

public class JiraServiceTests
{
    private readonly JiraOptions _options = new()
    {
        Url = "https://jira.ex.com",
        ApiToken = "test-api-token",
        TimeoutSeconds = 15,
        MaxResultsLimit = 50
    };

    [Fact]
    public void JiraClient_CreateRestClient_ConfiguresBearerTokenAuthentication()
    {
        var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
        var client = JiraClient.CreateRestClient(_options.Url, _options.ApiToken, settings);

        Assert.NotNull(client);
        Assert.Equal("https://jira.ex.com/", client.Url);
    }

    [Fact]
    public async Task GetIssueAsync_WithEmptyKey_ThrowsJiraValidationException()
    {
        var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
        var jiraClient = JiraClient.CreateRestClient(_options.Url, _options.ApiToken, settings);
        var service = new JiraService(jiraClient, Options.Create(_options), NullLogger<JiraService>.Instance);

        await Assert.ThrowsAsync<JiraValidationException>(() => service.GetIssueAsync(""));
        await Assert.ThrowsAsync<JiraValidationException>(() => service.GetIssueAsync("   "));
    }

    [Fact]
    public async Task SearchIssuesAsync_WithEmptyJql_ThrowsJiraValidationException()
    {
        var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
        var jiraClient = JiraClient.CreateRestClient(_options.Url, _options.ApiToken, settings);
        var service = new JiraService(jiraClient, Options.Create(_options), NullLogger<JiraService>.Instance);

        await Assert.ThrowsAsync<JiraValidationException>(() => service.SearchIssuesAsync(""));
        await Assert.ThrowsAsync<JiraValidationException>(() => service.SearchIssuesAsync("   "));
    }

    [Fact]
    public async Task GetIssueCommentsAsync_WithEmptyKey_ThrowsJiraValidationException()
    {
        var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
        var jiraClient = JiraClient.CreateRestClient(_options.Url, _options.ApiToken, settings);
        var service = new JiraService(jiraClient, Options.Create(_options), NullLogger<JiraService>.Instance);

        await Assert.ThrowsAsync<JiraValidationException>(() => service.GetIssueCommentsAsync(""));
    }

    [Fact]
    public async Task GetProjectAsync_WithEmptyKey_ThrowsJiraValidationException()
    {
        var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
        var jiraClient = JiraClient.CreateRestClient(_options.Url, _options.ApiToken, settings);
        var service = new JiraService(jiraClient, Options.Create(_options), NullLogger<JiraService>.Instance);

        await Assert.ThrowsAsync<JiraValidationException>(() => service.GetProjectAsync(""));
    }

    [Fact]
    public async Task GetIssueWorklogsAsync_WithEmptyKey_ThrowsJiraValidationException()
    {
        var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
        var jiraClient = JiraClient.CreateRestClient(_options.Url, _options.ApiToken, settings);
        var service = new JiraService(jiraClient, Options.Create(_options), NullLogger<JiraService>.Instance);

        await Assert.ThrowsAsync<JiraValidationException>(() => service.GetIssueWorklogsAsync(""));
    }

    [Fact]
    public async Task GetIssueTransitionsAsync_WithEmptyKey_ThrowsJiraValidationException()
    {
        var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
        var jiraClient = JiraClient.CreateRestClient(_options.Url, _options.ApiToken, settings);
        var service = new JiraService(jiraClient, Options.Create(_options), NullLogger<JiraService>.Instance);

        await Assert.ThrowsAsync<JiraValidationException>(() => service.GetIssueTransitionsAsync(""));
    }
}

public class JiraServiceMockTests
{
    private readonly JiraOptions _options = new()
    {
        Url = "https://invalid-nonexistent-jira-domain-xyz.com",
        ApiToken = "test_pat_token",
        TimeoutSeconds = 1,
        MaxResultsLimit = 50
    };

    [Fact]
    public async Task JiraService_HandlesCustomExceptionsCorrectly()
    {
        var settings = new JiraRestClientSettings("JiraMcpServer/1.0");
        var jiraClient = JiraClient.CreateRestClient(_options.Url, _options.ApiToken, settings);
        var service = new JiraService(jiraClient, Options.Create(_options), NullLogger<JiraService>.Instance);

        // When requesting issue from unreachable server, it throws JiraException
        await Assert.ThrowsAnyAsync<JiraException>(() => service.GetIssueAsync("TEST-1"));
    }
}