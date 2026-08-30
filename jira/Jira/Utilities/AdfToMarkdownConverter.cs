using System.Text;
using System.Text.Json;

namespace JiraMcpServer.Jira.Utilities;

/// <summary>
/// Converts Atlassian Document Format (ADF) JSON or plain text into clean, LLM-readable Markdown.
/// </summary>
public static class AdfToMarkdownConverter
{
    public static string Convert(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Null || element.ValueKind == JsonValueKind.Undefined)
        {
            return string.Empty;
        }

        if (element.ValueKind == JsonValueKind.String)
        {
            return element.GetString() ?? string.Empty;
        }

        if (element.ValueKind == JsonValueKind.Object)
        {
            var sb = new StringBuilder();
            ProcessNode(element, sb, 0);
            return sb.ToString().Trim();
        }

        return element.ToString() ?? string.Empty;
    }

    public static string Convert(string? rawJsonOrText)
    {
        if (string.IsNullOrWhiteSpace(rawJsonOrText))
        {
            return string.Empty;
        }

        var trimmed = rawJsonOrText.Trim();
        if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
        {
            try
            {
                using var doc = JsonDocument.Parse(trimmed);
                return Convert(doc.RootElement);
            }
            catch (JsonException)
            {
                // Not valid JSON, return as plain text
                return rawJsonOrText;
            }
        }

        return rawJsonOrText;
    }

    private static void ProcessNode(JsonElement node, StringBuilder sb, int indentLevel)
    {
        if (node.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var type = node.TryGetProperty("type", out var typeProp) ? typeProp.GetString() : null;

        switch (type)
        {
            case "doc":
                ProcessChildren(node, sb, indentLevel);
                break;

            case "paragraph":
                var paraSb = new StringBuilder();
                ProcessChildren(node, paraSb, indentLevel);
                var paraText = paraSb.ToString().Trim();
                if (!string.IsNullOrEmpty(paraText))
                {
                    sb.AppendLine(paraText);
                    sb.AppendLine();
                }
                break;

            case "heading":
                var level = 1;
                if (node.TryGetProperty("attrs", out var headAttrs) &&
                    headAttrs.TryGetProperty("level", out var lvlProp) &&
                    lvlProp.TryGetInt32(out var l))
                {
                    level = Math.Clamp(l, 1, 6);
                }

                var headSb = new StringBuilder();
                ProcessChildren(node, headSb, indentLevel);
                var headText = headSb.ToString().Trim();
                if (!string.IsNullOrEmpty(headText))
                {
                    sb.Append(new string('#', level)).Append(' ').AppendLine(headText);
                    sb.AppendLine();
                }
                break;

            case "bulletList":
                ProcessList(node, sb, isOrdered: false, indentLevel);
                sb.AppendLine();
                break;

            case "orderedList":
                ProcessList(node, sb, isOrdered: true, indentLevel);
                sb.AppendLine();
                break;

            case "listItem":
                ProcessChildren(node, sb, indentLevel);
                break;

            case "codeBlock":
                var lang = "";
                if (node.TryGetProperty("attrs", out var codeAttrs) &&
                    codeAttrs.TryGetProperty("language", out var langProp))
                {
                    lang = langProp.GetString() ?? "";
                }

                var codeSb = new StringBuilder();
                ProcessChildren(node, codeSb, indentLevel);
                sb.Append("```").AppendLine(lang);
                sb.AppendLine(codeSb.ToString().TrimEnd());
                sb.AppendLine("```");
                sb.AppendLine();
                break;

            case "blockquote":
                var quoteSb = new StringBuilder();
                ProcessChildren(node, quoteSb, indentLevel);
                var quoteLines = quoteSb.ToString().Trim().Split('\n');
                foreach (var line in quoteLines)
                {
                    sb.Append("> ").AppendLine(line.Trim());
                }
                sb.AppendLine();
                break;

            case "rule":
                sb.AppendLine("---");
                sb.AppendLine();
                break;

            case "text":
                var text = node.TryGetProperty("text", out var textProp) ? textProp.GetString() : "";
                if (!string.IsNullOrEmpty(text))
                {
                    sb.Append(FormatTextWithMarks(node, text));
                }
                break;

            case "hardBreak":
                sb.AppendLine();
                break;

            case "mention":
                if (node.TryGetProperty("attrs", out var mentionAttrs))
                {
                    var mentionText = mentionAttrs.TryGetProperty("text", out var mText)
                        ? mText.GetString()
                        : (mentionAttrs.TryGetProperty("id", out var mId) ? mId.GetString() : "user");
                    sb.Append(mentionText?.StartsWith('@') == true ? mentionText : $"@{mentionText}");
                }
                break;

            case "inlineCard":
            case "blockCard":
                if (node.TryGetProperty("attrs", out var cardAttrs) &&
                    cardAttrs.TryGetProperty("url", out var urlProp))
                {
                    var url = urlProp.GetString();
                    sb.Append($" [{url}]({url}) ");
                }
                break;

            case "table":
                ProcessTable(node, sb);
                break;

            default:
                // Fallback: process children of unknown container types
                ProcessChildren(node, sb, indentLevel);
                break;
        }
    }

    private static void ProcessChildren(JsonElement node, StringBuilder sb, int indentLevel)
    {
        if (node.TryGetProperty("content", out var contentProp) && contentProp.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in contentProp.EnumerateArray())
            {
                ProcessNode(child, sb, indentLevel);
            }
        }
    }

    private static void ProcessList(JsonElement listNode, StringBuilder sb, bool isOrdered, int indentLevel)
    {
        if (!listNode.TryGetProperty("content", out var items) || items.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        var index = 1;
        var indent = new string(' ', indentLevel * 2);

        foreach (var item in items.EnumerateArray())
        {
            var itemSb = new StringBuilder();
            ProcessNode(item, itemSb, indentLevel + 1);
            var itemText = itemSb.ToString().Trim();

            if (!string.IsNullOrEmpty(itemText))
            {
                var prefix = isOrdered ? $"{index}. " : "* ";
                sb.Append(indent).Append(prefix).AppendLine(itemText);
                index++;
            }
        }
    }

    private static void ProcessTable(JsonElement tableNode, StringBuilder sb)
    {
        if (!tableNode.TryGetProperty("content", out var rows) || rows.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        var isHeader = true;
        foreach (var row in rows.EnumerateArray())
        {
            if (!row.TryGetProperty("content", out var cells) || cells.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            var cellValues = new List<string>();
            foreach (var cell in cells.EnumerateArray())
            {
                var cellSb = new StringBuilder();
                ProcessChildren(cell, cellSb, 0);
                cellValues.Add(cellSb.ToString().Replace("\n", " ").Trim());
            }

            sb.Append("| ").Append(string.Join(" | ", cellValues)).AppendLine(" |");

            if (isHeader)
            {
                sb.Append("| ").Append(string.Join(" | ", cellValues.Select(_ => "---"))).AppendLine(" |");
                isHeader = false;
            }
        }

        sb.AppendLine();
    }

    private static string FormatTextWithMarks(JsonElement textNode, string text)
    {
        if (!textNode.TryGetProperty("marks", out var marks) || marks.ValueKind != JsonValueKind.Array)
        {
            return text;
        }

        var formatted = text;
        foreach (var mark in marks.EnumerateArray())
        {
            var markType = mark.TryGetProperty("type", out var markTypeProp) ? markTypeProp.GetString() : null;

            switch (markType)
            {
                case "strong":
                    formatted = $"**{formatted}**";
                    break;
                case "em":
                    formatted = $"*{formatted}*";
                    break;
                case "code":
                    formatted = $"`{formatted}`";
                    break;
                case "strike":
                    formatted = $"~~{formatted}~~";
                    break;
                case "link":
                    if (mark.TryGetProperty("attrs", out var linkAttrs) &&
                        linkAttrs.TryGetProperty("href", out var hrefProp))
                    {
                        var href = hrefProp.GetString();
                        formatted = $"[{formatted}]({href})";
                    }
                    break;
            }
        }

        return formatted;
    }
}
