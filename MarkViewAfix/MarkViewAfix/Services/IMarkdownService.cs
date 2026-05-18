namespace MarkViewAfix.Services;

public interface IMarkdownService
{
    string RenderToHtml(string markdownContent);
}
