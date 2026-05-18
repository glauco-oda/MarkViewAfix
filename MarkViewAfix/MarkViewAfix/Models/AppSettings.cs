namespace MarkViewAfix.Models;

public class AppSettings
{
    public bool IsDarkTheme { get; set; }
    public LayoutMode LayoutMode { get; set; } = LayoutMode.ReaderOnly;
    public bool IsAutoSaveEnabled { get; set; }
    public bool IsLineNumbersVisible { get; set; }
}
