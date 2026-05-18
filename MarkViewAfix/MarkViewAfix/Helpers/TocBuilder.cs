using MarkViewAfix.Models;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

namespace MarkViewAfix.Helpers;

public static class TocBuilder
{
    // Markdig com AutoIdentifiers gera: <h2 id="section-name">Section Name</h2>
    private static readonly Regex HeadingRegex = new(
        @"<h([1-3])\s[^>]*id=""([^""]+)""[^>]*>(.*?)</h[1-3]>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex TagRegex = new(@"<[^>]+>", RegexOptions.Compiled);

    public static List<TocItem> Build(string html)
    {
        var items = new List<TocItem>();
        foreach (Match m in HeadingRegex.Matches(html))
        {
            var level = int.Parse(m.Groups[1].Value);
            var anchorId = m.Groups[2].Value;
            var title = WebUtility.HtmlDecode(TagRegex.Replace(m.Groups[3].Value, "")).Trim();
            if (!string.IsNullOrEmpty(title))
                items.Add(new TocItem { Level = level, Title = title, AnchorId = anchorId });
        }
        return items;
    }
}
