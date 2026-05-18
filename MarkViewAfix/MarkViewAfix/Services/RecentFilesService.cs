using MarkViewAfix.Models;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace MarkViewAfix.Services;

public class RecentFilesService : IRecentFilesService
{
    private const int MaxItems = 10;

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MarkViewAfix", "recent.json");

    private readonly List<RecentFile> _items;

    public RecentFilesService()
    {
        _items = Load();
    }

    public void Add(string path)
    {
        _items.RemoveAll(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase));
        _items.Insert(0, new RecentFile { Path = path, LastOpened = DateTime.Now });
        if (_items.Count > MaxItems)
            _items.RemoveRange(MaxItems, _items.Count - MaxItems);
        Save();
    }

    public IReadOnlyList<RecentFile> GetAll() => _items.AsReadOnly();

    public void Remove(string path)
    {
        _items.RemoveAll(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase));
        Save();
    }

    private static List<RecentFile> Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<List<RecentFile>>(json) ?? new();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"RecentFiles load failed: {ex.Message}");
        }
        return new();
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var json = JsonSerializer.Serialize(_items, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"RecentFiles save failed: {ex.Message}");
        }
    }
}
