using MarkViewAfix.Models;

namespace MarkViewAfix.Services;

public interface IRecentFilesService
{
    void Add(string path);
    IReadOnlyList<RecentFile> GetAll();
    void Remove(string path);
}
