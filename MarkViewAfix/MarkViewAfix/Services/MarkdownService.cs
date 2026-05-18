using Markdig;

namespace MarkViewAfix.Services;

public class MarkdownService : IMarkdownService
{
    private static readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Build();

    public string RenderToHtml(string markdownContent)
        => Markdown.ToHtml(markdownContent, _pipeline);
}
