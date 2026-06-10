namespace MarkViewAfix.Services;

public interface IDiffService
{
    string GenerateDiffHtml(string oldText, string newText, bool isDarkTheme);
}
