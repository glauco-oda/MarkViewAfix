using System.IO;
using System.Text.Json.Serialization;

namespace MarkViewAfix.Models;

public class RecentFile
{
    public string Path { get; set; } = string.Empty;
    public DateTime LastOpened { get; set; }

    [JsonIgnore]
    public bool Exists => File.Exists(Path);

    [JsonIgnore]
    public string FileName => System.IO.Path.GetFileName(Path);

    [JsonIgnore]
    public string DisplayName => Exists ? FileName : $"⚠ {FileName}";
}
