using System.Net;
using System.Text;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

namespace MarkViewAfix.Services;

public class DiffService : IDiffService
{
    public string GenerateDiffHtml(string oldText, string newText, bool isDarkTheme)
    {
        var model = new SideBySideDiffBuilder(new DiffPlex.Differ())
                        .BuildDiffModel(oldText, newText);

        var sb = new StringBuilder(capacity: 64 * 1024);
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\">");
        sb.Append(BuildCss(isDarkTheme));
        sb.Append("</head><body>");
        sb.Append("<div id=\"scroller\" class=\"scroller\">");
        sb.Append("<table class=\"diff-table\"><thead><tr>");
        sb.Append("<th class=\"ln\"></th><th class=\"col-head\">Original</th>");
        sb.Append("<th class=\"ln\"></th><th class=\"col-head\">Modificado</th>");
        sb.Append("</tr></thead><tbody>");

        var oldLines = model.OldText.Lines;
        var newLines = model.NewText.Lines;
        int rowCount = Math.Max(oldLines.Count, newLines.Count);
        int diffIndex = 0;

        for (int i = 0; i < rowCount; i++)
        {
            var oldLine = i < oldLines.Count ? oldLines[i] : null;
            var newLine = i < newLines.Count ? newLines[i] : null;

            bool oldChanged = oldLine is not null && oldLine.Type is not (ChangeType.Unchanged or ChangeType.Imaginary);
            bool newChanged = newLine is not null && newLine.Type is not (ChangeType.Unchanged or ChangeType.Imaginary);
            bool isChanged = oldChanged || newChanged;

            string idAttr = "";
            string rowClass = isChanged ? "changed diff-marker" : "unchanged";
            if (isChanged) { diffIndex++; idAttr = $" id=\"diff-{diffIndex}\""; }

            sb.Append($"<tr{idAttr} class=\"{rowClass}\">");
            AppendCell(sb, oldLine, isOld: true);
            AppendCell(sb, newLine, isOld: false);
            sb.Append("</tr>");
        }

        sb.Append("</tbody></table></div>");
        sb.Append(BuildJs());
        sb.Append("</body></html>");
        return sb.ToString();
    }

    private static void AppendCell(StringBuilder sb, DiffPiece? line, bool isOld)
    {
        if (line is null || line.Type == ChangeType.Imaginary)
        {
            sb.Append("<td class=\"ln\"></td><td class=\"content empty\"></td>");
            return;
        }

        var lnClass = isOld ? "ln" : "ln ln-right";
        var lineNum = line.Position.HasValue ? line.Position.Value.ToString() : "";
        sb.Append($"<td class=\"{lnClass}\">{lineNum}</td>");

        var contentClass = line.Type switch
        {
            ChangeType.Deleted  => "content del",
            ChangeType.Inserted => "content ins",
            ChangeType.Modified => isOld ? "content del" : "content ins",
            _                   => "content"
        };
        sb.Append($"<td class=\"{contentClass}\">");

        if (line.SubPieces is { Count: > 0 } && line.Type != ChangeType.Unchanged)
        {
            foreach (var p in line.SubPieces)
            {
                var cls = p.Type switch
                {
                    ChangeType.Deleted  => isOld ? "wd" : "",
                    ChangeType.Inserted => isOld ? "" : "wi",
                    ChangeType.Modified => isOld ? "wd" : "wi",
                    _ => ""
                };
                var text = WebUtility.HtmlEncode(p.Text ?? "");
                sb.Append(cls.Length > 0 ? $"<span class=\"{cls}\">{text}</span>" : text);
            }
        }
        else
        {
            sb.Append(WebUtility.HtmlEncode(line.Text ?? ""));
        }

        sb.Append("</td>");
    }

    private static string BuildCss(bool dark)
    {
        var bg       = dark ? "#0B1C30" : "#FFFFFF";
        var fg       = dark ? "#EAF1FF" : "#1A1A1A";
        var border   = dark ? "#182559" : "#D8DCF0";
        var lnFg     = dark ? "#5A7099" : "#AAAAAA";
        var lnBg     = dark ? "#07164B" : "#F4F6FF";
        var headBg   = dark ? "#0D1F3C" : "#EEF2FF";
        var headFg   = dark ? "#B8C4FF" : "#182559";

        var delBg    = dark ? "#3D1515" : "#FFEAEA";
        var delWd    = dark ? "#6B2020" : "#FFBBBB";
        var insBg    = dark ? "#0F3320" : "#EAFFEA";
        var insWd    = dark ? "#1B6035" : "#AAFFAA";

        return $$"""
        <style>
        *{box-sizing:border-box;margin:0;padding:0}
        body{background:{{bg}};color:{{fg}};font-family:'Cascadia Code','Fira Code',Consolas,monospace;font-size:13px;line-height:1.5}
        .scroller{height:100vh;overflow:auto}
        .diff-table{width:100%;border-collapse:collapse;table-layout:fixed;white-space:pre}
        .diff-table thead th{position:sticky;top:0;z-index:10;background:{{headBg}};color:{{headFg}};font-size:11px;font-weight:600;letter-spacing:.05em;padding:4px 10px;border-bottom:2px solid {{border}}}
        .diff-table thead th.ln{width:52px}
        .diff-table thead th.col-head{border-right:1px solid {{border}}}
        .ln{width:52px;min-width:52px;max-width:52px;color:{{lnFg}};background:{{lnBg}};text-align:right;padding:2px 8px 2px 4px;user-select:none;border-right:1px solid {{border}};vertical-align:top;font-size:11px}
        .ln-right{border-left:2px solid {{border}}}
        .content{padding:2px 12px;overflow:hidden;text-overflow:ellipsis;vertical-align:top}
        .content.del{background:{{delBg}}}
        .content.ins{background:{{insBg}}}
        .content.empty{background:repeating-linear-gradient(45deg,transparent,transparent 5px,rgba(128,128,128,.05) 5px,rgba(128,128,128,.05) 10px)}
        .wd{background:{{delWd}};border-radius:2px}
        .wi{background:{{insWd}};border-radius:2px}
        tr.active-diff .content{outline:2px solid #E4BA27;outline-offset:-2px}
        ::-webkit-scrollbar{width:10px;height:10px}
        ::-webkit-scrollbar-track{background:{{bg}}}
        ::-webkit-scrollbar-thumb{background:{{lnFg}};border-radius:5px;border:2px solid {{bg}}}
        </style>
        """;
    }

    private static string BuildJs() => """
        <script>
        let totalDiffs = 0;

        function init() {
            totalDiffs = document.querySelectorAll('.diff-marker').length;
            window.chrome.webview.postMessage(JSON.stringify({ type: 'TotalDiffs', count: totalDiffs }));
        }

        function navigateDiff(index) {
            document.querySelectorAll('.active-diff').forEach(el => el.classList.remove('active-diff'));
            if (index < 1 || index > totalDiffs) return;
            const row = document.getElementById('diff-' + index);
            if (!row) return;
            row.classList.add('active-diff');
            const s = document.getElementById('scroller');
            const top = row.offsetTop - Math.floor(s.clientHeight / 3);
            s.scrollTo({ top: top > 0 ? top : 0, behavior: 'smooth' });
        }

        window.chrome.webview.addEventListener('message', e => {
            try {
                const msg = JSON.parse(e.data);
                if (msg.type === 'Navigate') navigateDiff(msg.index);
            } catch {}
        });

        window.onload = init;
        </script>
        """;
}
