namespace MarkViewAfix.Services;

public interface IExportService
{
    Task ExportHtmlAsync(string bodyHtml, bool isDark, string outputPath);
}
