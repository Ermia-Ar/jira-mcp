# Jira MCP Server

A production-quality, read-only **Model Context Protocol (MCP)** server built in **.NET 10** that connects AI coding assistants (such as **Claude Code**, **Codex CLI**, or any MCP-compliant client) to Jira Data Center / Server or Jira Cloud instances (e.g. `https://jira.mamrp.com`).

---

## Architecture

```text
MCP Client (Claude Code / Codex CLI)
    ↓ (JSON-RPC over stdio)
MCP Tools (jira_get_issue, jira_search_issues, ...)
    ↓
IJiraService (Application Layer)
    ↓
Jira.Api (NuGet SDK Client)
    ↓ (Bearer / PAT Authentication)
Jira REST API (https://jira.mamrp.com)
```

All Jira API communication, authentication, endpoint routing, and serialization are managed exclusively through the `Jira.Api` NuGet package.

---

## Authentication: Personal Access Token (Bearer)

This server uses **Personal Access Token (PAT)** authentication configured directly through `Jira.Api`:

```http
Authorization: Bearer <PERSONAL_ACCESS_TOKEN>
```

It **does not require** a Jira username or email address. Only the Jira URL and the Personal Access Token are needed.

---

## Features

- **Powered by `Jira.Api`**: Fully delegates Jira REST API communication and client management to the `Jira.Api` NuGet package.
- **Strictly Read-Only**: Safe information retrieval without risk of unintentional ticket mutations.
- **Personal Access Token (Bearer)**: Direct Bearer token authentication without username/password or Basic auth.
- **Atlassian Document Format (ADF) to Markdown**: Automatically converts Jira rich-text descriptions, comments, and worklogs into clean Markdown for AI agents.
- **Standard `stdio` Transport**: Seamlessly integrates with Claude Code, Codex CLI, Cursor, and other MCP clients over standard I/O.
- **Resilient Error & Rate Limit Handling**: Gracefully handles 401, 403, 404, and 429 rate limits without exposing sensitive credentials or crashing.
- **Pure Stderr Logging**: Keeps `stdout` strictly dedicated to JSON-RPC protocol traffic, routing all diagnostic logs to `stderr`.

---

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Jira instance (e.g. `https://jira.mamrp.com`)
- Jira Personal Access Token (PAT)

---

## Configuration

The server reads configuration from standard environment variables or application configuration:

| Variable | Required | Default | Description |
| :--- | :---: | :---: | :--- |
| `JIRA_URL` | **Yes** | — | Base URL of the Jira instance (e.g. `https://jira.mamrp.com`) |
| `JIRA_API_TOKEN` | **Yes** | — | Jira Personal Access Token (PAT) |
| `JIRA_TIMEOUT_SECONDS` | No | `30` | Request timeout in seconds |
| `JIRA_MAX_RESULTS_LIMIT` | No | `100` | Hard upper bound for JQL search results |

> 🔒 **Security Notice**: Credentials are never logged, never returned in MCP tool outputs, and never included in error stack traces.

---

## Available MCP Tools

### 1. `jira_get_issue`
Retrieve comprehensive details for a specific Jira issue/ticket.

- **Parameters**:
  - `issueKey` (*string, required*): The Jira issue key (e.g. `SH-820`, `SH-875`, `PROJ-123`) or issue ID.
- **Output**: Summary, description (rendered as markdown), status, priority, issue type, assignee, reporter, creator, project, labels, components, created/updated/due dates, resolution, fix versions, parent issue, epic info, story points, time tracking, and browse URL.

### 2. `jira_search_issues`
Search for issues using Jira Query Language (JQL).

- **Parameters**:
  - `jql` (*string, required*): The JQL search string (e.g. `project = SH AND status = 'In Progress' ORDER BY updated DESC`).
  - `maxResults` (*integer, optional, default: 20*): Maximum number of matching issues to return (1-100).
  - `startAt` (*integer, optional, default: 0*): Pagination start index.
- **Output**: Total count, start index, returned count, and issue summaries (`key`, `summary`, `status`, `priority`, `issueType`, `assignee`, `reporter`, `updated`, `created`, `url`).

### 3. `jira_get_issue_comments`
Retrieve discussion comments on a Jira issue.

- **Parameters**:
  - `issueKey` (*string, required*): The Jira issue key (e.g. `SH-820`).
  - `maxResults` (*integer, optional, default: 50*): Maximum number of comments to fetch.
- **Output**: List of comments with `id`, `author`, `created`, `updated`, and `body` (converted to readable Markdown).

### 4. `jira_get_project`
Retrieve metadata and details for a Jira project.

- **Parameters**:
  - `projectKey` (*string, required*): The Jira project key (e.g. `SH`, `PROJ`) or project ID.
- **Output**: Project `key`, `id`, `name`, `description`, `lead`, `projectTypeKey`, `projectCategory`, and `url`.

### 5. `jira_get_issue_worklogs`
Retrieve time tracking and logged work entries on a Jira issue.

- **Parameters**:
  - `issueKey` (*string, required*): The Jira issue key (e.g. `SH-820`).
- **Output**: List of worklogs with `id`, `author`, `timeSpent`, `timeSpentSeconds`, `started`, `created`, `updated`, and `comment`.

### 6. `jira_get_issue_transitions`
Retrieve available workflow transitions for an issue (*read-only*).

- **Parameters**:
  - `issueKey` (*string, required*): The Jira issue key (e.g. `SH-820`).
- **Output**: List of possible transitions with `id`, `name`, `toStatus`, `toStatusCategory`, `hasScreen`, and `isGlobal`.

---

## MCP Client Configuration

### Claude Code

Add the server to your Claude Code configuration using the CLI:

```bash
claude mcp add jira -- dotnet run --project /path/to/jira/jira/jira.csproj \
  -e JIRA_URL="https://jira.mamrp.com" \
  -e JIRA_API_TOKEN="your_personal_access_token"
```

Or add it directly to your `~/.claude/settings.json` or project `.claude.json`:

```json
{
  "mcpServers": {
    "jira": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "/absolute/path/to/jira/jira/jira.csproj"
      ],
      "env": {
        "JIRA_URL": "https://jira.mamrp.com",
        "JIRA_API_TOKEN": "your_personal_access_token"
      }
    }
  }
}
```

---

### Codex CLI

Add to your Codex CLI configuration (`~/.codex/config.json`):

```json
{
  "mcp": {
    "servers": {
      "jira": {
        "transport": "stdio",
        "command": "dotnet",
        "args": [
          "run",
          "--project",
          "/absolute/path/to/jira/jira/jira.csproj"
        ],
        "env": {
          "JIRA_URL": "https://jira.mamrp.com",
          "JIRA_API_TOKEN": "your_personal_access_token"
        }
      }
    }
  }
}
```

---

## Running Standalone

```bash
JIRA_URL="https://jira.mamrp.com" \
JIRA_API_TOKEN="YOUR_PERSONAL_ACCESS_TOKEN" \
dotnet run --project jira/jira.csproj
```

---

## Building and Testing

### Build Solution

```bash
dotnet build
```

### Run Tests

```bash
dotnet test
```

---

## License

MIT
