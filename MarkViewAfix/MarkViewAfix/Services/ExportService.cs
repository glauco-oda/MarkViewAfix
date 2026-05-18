using System.Diagnostics;
using System.IO;
using System.Text;

namespace MarkViewAfix.Services;

public class ExportService : IExportService
{
    private static readonly string AssetsPath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");

    public async Task ExportHtmlAsync(string bodyHtml, bool isDark, string outputPath)
    {
        var theme = isDark ? "dark" : "light";
        var hlCssFile = isDark ? "atom-one-dark.min.css" : "atom-one-light.min.css";

        var themeCss = await ReadAssetAsync($"themes/{theme}.css");
        var hlCss = await ReadAssetAsync($"highlight/{hlCssFile}");
        var hlJs = await ReadAssetAsync("highlight/highlight.min.js");

        var html = $"""
            <!DOCTYPE html>
            <html>
            <head>
              <meta charset="utf-8">
              <style>{themeCss}</style>
              <style>{hlCss}</style>
            </head>
            <body>
              {bodyHtml}
              <script>{hlJs}</script>
              <script>hljs.highlightAll();</script>
            </body>
            </html>
            """;

        await File.WriteAllTextAsync(outputPath, html, Encoding.UTF8);
    }

    private static async Task<string> ReadAssetAsync(string relativePath)
    {
        var fullPath = Path.Combine(AssetsPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        try
        {
            return await File.ReadAllTextAsync(fullPath);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"ReadAsset failed for {fullPath}: {ex.Message}");
            return string.Empty;
        }
    }
}
