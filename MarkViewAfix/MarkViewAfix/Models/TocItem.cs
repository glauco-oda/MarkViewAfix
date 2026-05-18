namespace MarkViewAfix.Models;

public class TocItem
{
    public int Level { get; init; }
    public string Title { get; init; } = string.Empty;
    public string AnchorId { get; init; } = string.Empty;
}
