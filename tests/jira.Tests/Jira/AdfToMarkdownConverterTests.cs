using JiraMcpServer.Jira.Utilities;

namespace JiraMcpServer.Tests.Jira;

public class AdfToMarkdownConverterTests
{
    [Fact]
    public void Convert_NullOrEmpty_ReturnsEmptyString()
    {
        Assert.Equal("", AdfToMarkdownConverter.Convert((string?)null));
        Assert.Equal("", AdfToMarkdownConverter.Convert(""));
        Assert.Equal("", AdfToMarkdownConverter.Convert("   "));
    }

    [Fact]
    public void Convert_PlainTextString_ReturnsSameText()
    {
        var input = "This is a simple plain text description.";
        var result = AdfToMarkdownConverter.Convert(input);
        Assert.Equal(input, result);
    }

    [Fact]
    public void Convert_SimpleParagraphAdf_ReturnsParagraphText()
    {
        var json = """
        {
            "type": "doc",
            "version": 1,
            "content": [
                {
                    "type": "paragraph",
                    "content": [
                        {
                            "type": "text",
                            "text": "Hello, Jira MCP Server!"
                        }
                    ]
                }
            ]
        }
        """;

        var result = AdfToMarkdownConverter.Convert(json);
        Assert.Equal("Hello, Jira MCP Server!", result);
    }

    [Fact]
    public void Convert_FormattedTextWithMarks_RendersMarkdown()
    {
        var json = """
        {
            "type": "doc",
            "version": 1,
            "content": [
                {
                    "type": "paragraph",
                    "content": [
                        {
                            "type": "text",
                            "text": "bold text",
                            "marks": [{ "type": "strong" }]
                        },
                        {
                            "type": "text",
                            "text": " and "
                        },
                        {
                            "type": "text",
                            "text": "italic text",
                            "marks": [{ "type": "em" }]
                        },
                        {
                            "type": "text",
                            "text": " and "
                        },
                        {
                            "type": "text",
                            "text": "code text",
                            "marks": [{ "type": "code" }]
                        },
                        {
                            "type": "text",
                            "text": " and "
                        },
                        {
                            "type": "text",
                            "text": "link text",
                            "marks": [{ "type": "link", "attrs": { "href": "https://example.com" } }]
                        }
                    ]
                }
            ]
        }
        """;

        var result = AdfToMarkdownConverter.Convert(json);
        Assert.Contains("**bold text**", result);
        Assert.Contains("*italic text*", result);
        Assert.Contains("`code text`", result);
        Assert.Contains("[link text](https://example.com)", result);
    }

    [Fact]
    public void Convert_HeadingsAndListsAndCodeBlock_RendersProperMarkdown()
    {
        var json = """
        {
            "type": "doc",
            "version": 1,
            "content": [
                {
                    "type": "heading",
                    "attrs": { "level": 2 },
                    "content": [{ "type": "text", "text": "Section Title" }]
                },
                {
                    "type": "bulletList",
                    "content": [
                        {
                            "type": "listItem",
                            "content": [{ "type": "paragraph", "content": [{ "type": "text", "text": "Item 1" }] }]
                        },
                        {
                            "type": "listItem",
                            "content": [{ "type": "paragraph", "content": [{ "type": "text", "text": "Item 2" }] }]
                        }
                    ]
                },
                {
                    "type": "codeBlock",
                    "attrs": { "language": "csharp" },
                    "content": [{ "type": "text", "text": "var x = 42;" }]
                }
            ]
        }
        """;

        var result = AdfToMarkdownConverter.Convert(json);
        Assert.Contains("## Section Title", result);
        Assert.Contains("* Item 1", result);
        Assert.Contains("* Item 2", result);
        Assert.Contains("```csharp", result);
        Assert.Contains("var x = 42;", result);
    }

    [Fact]
    public void Convert_Table_RendersMarkdownTable()
    {
        var json = """
        {
            "type": "doc",
            "version": 1,
            "content": [
                {
                    "type": "table",
                    "content": [
                        {
                            "type": "tableRow",
                            "content": [
                                { "type": "tableHeader", "content": [{ "type": "paragraph", "content": [{ "type": "text", "text": "Col 1" }] }] },
                                { "type": "tableHeader", "content": [{ "type": "paragraph", "content": [{ "type": "text", "text": "Col 2" }] }] }
                            ]
                        },
                        {
                            "type": "tableRow",
                            "content": [
                                { "type": "tableCell", "content": [{ "type": "paragraph", "content": [{ "type": "text", "text": "Val 1" }] }] },
                                { "type": "tableCell", "content": [{ "type": "paragraph", "content": [{ "type": "text", "text": "Val 2" }] }] }
                            ]
                        }
                    ]
                }
            ]
        }
        """;

        var result = AdfToMarkdownConverter.Convert(json);
        Assert.Contains("| Col 1 | Col 2 |", result);
        Assert.Contains("| --- | --- |", result);
        Assert.Contains("| Val 1 | Val 2 |", result);
    }
}
