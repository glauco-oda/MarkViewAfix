using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MarkViewAfix.Helpers;
using MarkViewAfix.Models;
using MarkViewAfix.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;

namespace MarkViewAfix.ViewModels;

public partial class MainViewModel : BaseViewModel
{
    private readonly IMarkdownService _markdownService;
    private readonly IRecentFilesService _recentFilesService;
    private readonly IExportService _exportService;
    private string _lastBodyHtml = string.Empty;
    private bool _settingsLoaded;
    private string _currentFilePath = string.Empty;
    private readonly DispatcherTimer _previewTimer;
    private readonly DispatcherTimer _autoSaveTimer;
    private int _findStartIndex;
    private LayoutMode _priorLayoutMode = LayoutMode.ReaderOnly;

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MarkViewAfix", "settings.json");

    [ObservableProperty] private string currentFileName = "Nenhum arquivo aberto";
    [ObservableProperty] private bool isDarkTheme;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string renderedHtml = string.Empty;
    [ObservableProperty] private string editorText = string.Empty;
    [ObservableProperty] private bool hasUnsavedChanges;
    [ObservableProperty] private LayoutMode layoutMode = LayoutMode.ReaderOnly;
    [ObservableProperty] private bool isFindReplaceVisible;
    [ObservableProperty] private string findText = string.Empty;
    [ObservableProperty] private string replaceText = string.Empty;
    [ObservableProperty] private bool matchCase;
    [ObservableProperty] private int wordCount;
    [ObservableProperty] private int charCount;
    [ObservableProperty] private int lineCount;
    [ObservableProperty] private bool isAutoSaveEnabled;
    [ObservableProperty] private bool isZenMode;
    [ObservableProperty] private bool isLineNumbersVisible;
    [ObservableProperty] private bool replaceInSelection;

    public bool IsNotBusy => !IsBusy;
    public bool HasFile => !string.IsNullOrEmpty(_currentFilePath);
    public string WindowTitle => HasUnsavedChanges
        ? $"MarkViewAfix — {CurrentFileName} *"
        : $"MarkViewAfix — {CurrentFileName}";

    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(IsNotBusy));
    partial void OnCurrentFileNameChanged(string value) => OnPropertyChanged(nameof(WindowTitle));
    partial void OnHasUnsavedChangesChanged(bool value) => OnPropertyChanged(nameof(WindowTitle));
    partial void OnLayoutModeChanged(LayoutMode value)
    {
        if (_settingsLoaded) SaveSettings();
        LayoutModeChanged?.Invoke(value);
    }
    partial void OnIsDarkThemeChanged(bool value)
    {
        if (_settingsLoaded) SaveSettings();
        if (!string.IsNullOrEmpty(_lastBodyHtml)) RenderedHtml = BuildPage(_lastBodyHtml);
    }
    partial void OnEditorTextChanged(string value)
    {
        HasUnsavedChanges = true;
        _findStartIndex = 0;
        _previewTimer.Stop();
        _previewTimer.Start();
        if (IsAutoSaveEnabled) { _autoSaveTimer.Stop(); _autoSaveTimer.Start(); }
    }
    partial void OnIsZenModeChanged(bool value) => ZenModeChanged?.Invoke(value);
    partial void OnIsAutoSaveEnabledChanged(bool value) { if (_settingsLoaded) SaveSettings(); if (!value) _autoSaveTimer.Stop(); }
    partial void OnIsLineNumbersVisibleChanged(bool value) { if (_settingsLoaded) SaveSettings(); }
    partial void OnReplaceInSelectionChanged(bool value) => _findStartIndex = 0;

    public event Action<string>? ScrollToAnchorRequested;
    public event Action<int, int>? SelectTextRequested;
    public event Action<string, string>? InsertMarkdownRequested;
    public event Action? FocusEditorRequested;
    public event Action<LayoutMode>? LayoutModeChanged;
    public event Action<bool>? ZenModeChanged;
    public Func<string, Task>? ExportPdfHandler { get; set; }
    public Func<(int start, int length)>? GetSelectionHandler { get; set; }

    public ObservableCollection<TocItem> TocItems { get; } = new();
    public ObservableCollection<RecentFile> RecentFiles { get; } = new();

    public MainViewModel(IMarkdownService markdownService,
                         IRecentFilesService recentFilesService,
                         IExportService exportService)
    {
        _markdownService = markdownService;
        _recentFilesService = recentFilesService;
        _exportService = exportService;
        _previewTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _previewTimer.Tick += OnPreviewTimerTick;
        _autoSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _autoSaveTimer.Tick += OnAutoSaveTimerTick;
        LoadSettings();
        RefreshRecentFiles();
    }

    private void OnPreviewTimerTick(object? sender, EventArgs e)
    {
        _previewTimer.Stop();
        var bodyHtml = _markdownService.RenderToHtml(EditorText);
        _lastBodyHtml = bodyHtml;
        UpdateToc(bodyHtml);
        RenderedHtml = BuildPage(bodyHtml);
        UpdateCounts();
    }

    private void OnAutoSaveTimerTick(object? sender, EventArgs e)
    {
        _autoSaveTimer.Stop();
        if (!string.IsNullOrEmpty(_currentFilePath) && HasUnsavedChanges) DoSave();
    }

    [RelayCommand] private void ToggleTheme() => IsDarkTheme = !IsDarkTheme;

    [RelayCommand]
    private void OpenDiff()
    {
        var diffWindow = App.ServiceProvider.GetRequiredService<Views.DiffWindow>();
        diffWindow.Owner = App.Current.MainWindow;
        if (!string.IsNullOrEmpty(_currentFilePath))
            diffWindow.PreloadFile(_currentFilePath);
        diffWindow.Show();
    }

    [RelayCommand]
    private void OpenFile()
    {
        var dialog = new OpenFileDialog { Filter = "Markdown files (*.md)|*.md|All files (*.*)|*.*", Title = "Abrir arquivo Markdown" };
        if (dialog.ShowDialog() != true) return;
        OpenMarkdownFile(dialog.FileName);
    }

    [RelayCommand]
    private void OpenRecent(RecentFile file)
    {
        if (!file.Exists)
        {
            MessageBox.Show($"Arquivo nao encontrado:\n{file.Path}", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            _recentFilesService.Remove(file.Path);
            RefreshRecentFiles();
            return;
        }
        OpenMarkdownFile(file.Path);
    }

    [RelayCommand]
    private void SaveFile()
    {
        if (string.IsNullOrEmpty(_currentFilePath))
        {
            SaveFileAs();
        }
        else
        {
            DoSave();
        }
    }

    [RelayCommand]
    private void SaveFileAs()
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Markdown files (*.md)|*.md|All files (*.*)|*.*",
            FileName = string.IsNullOrEmpty(_currentFilePath) ? "Sem título.md" : Path.GetFileName(_currentFilePath),
            Title = "Salvar arquivo Markdown como..."
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            File.WriteAllText(dialog.FileName, EditorText);
            _currentFilePath = dialog.FileName;
            CurrentFileName = Path.GetFileName(dialog.FileName);
            HasUnsavedChanges = false;
            _recentFilesService.Add(dialog.FileName);
            RefreshRecentFiles();
            OnPropertyChanged(nameof(HasFile));
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MessageBox.Show($"Erro ao salvar como:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void NewFile()
    {
        if (!CheckUnsavedChanges()) return;

        _currentFilePath = string.Empty;
        EditorText = string.Empty;
        CurrentFileName = "Sem título.md";
        HasUnsavedChanges = false;
        
        var bodyHtml = string.Empty;
        _lastBodyHtml = bodyHtml;
        UpdateToc(bodyHtml);
        RenderedHtml = BuildPage(bodyHtml);
        UpdateCounts();
        OnPropertyChanged(nameof(HasFile));

        LayoutMode = LayoutMode.Split;
    }

    internal bool CheckUnsavedChanges()
    {
        if (!HasUnsavedChanges) return true;

        var result = MessageBox.Show(
            "Você tem alterações não salvas. Deseja salvá-las antes de prosseguir?",
            "Alterações não salvas",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            SaveFile();
            return !HasUnsavedChanges;
        }
        else if (result == MessageBoxResult.No)
        {
            return true;
        }
        
        return false; // Cancelar
    }

    [RelayCommand]
    private void SetLayout(string mode)
    {
        LayoutMode = mode switch
        {
            "EditorOnly" => LayoutMode.EditorOnly,
            "Split"      => LayoutMode.Split,
            _            => LayoutMode.ReaderOnly,
        };
    }

    [RelayCommand]
    private void ToggleZenMode()
    {
        if (!IsZenMode) { _priorLayoutMode = LayoutMode; IsZenMode = true; }
        else { LayoutMode = _priorLayoutMode; IsZenMode = false; }
    }
    [RelayCommand] private void ToggleAutoSave() => IsAutoSaveEnabled = !IsAutoSaveEnabled;
    [RelayCommand] private void ToggleLineNumbers() => IsLineNumbersVisible = !IsLineNumbersVisible;
    [RelayCommand]
    private void OpenFindReplace()
    {
        if (LayoutMode == LayoutMode.ReaderOnly) SetLayout("EditorOnly");
        IsFindReplaceVisible = true;
        FocusEditorRequested?.Invoke();
    }
    [RelayCommand] private void CloseFindReplace() => IsFindReplaceVisible = false;

    private (int start, int length) GetSearchRange()
    {
        if (ReplaceInSelection && GetSelectionHandler is not null)
        {
            var (selStart, selLen) = GetSelectionHandler();
            if (selLen > 0) return (selStart, selLen);
        }
        return (0, EditorText.Length);
    }

    [RelayCommand]
    private void FindNext()
    {
        if (string.IsNullOrEmpty(FindText)) return;
        var cmp = MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var (searchFrom, searchLen) = GetSearchRange();
        if (searchFrom + searchLen > EditorText.Length) searchLen = EditorText.Length - searchFrom;
        var searchText = EditorText.Substring(searchFrom, searchLen);
        var localStart = Math.Min(_findStartIndex, searchLen);
        var idx = searchText.IndexOf(FindText, localStart, cmp);
        if (idx < 0 && localStart > 0) { _findStartIndex = 0; idx = searchText.IndexOf(FindText, 0, cmp); }
        if (idx < 0) { MessageBox.Show("Texto não encontrado.", "Localizar", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        _findStartIndex = idx + FindText.Length;
        SelectTextRequested?.Invoke(searchFrom + idx, FindText.Length);
    }

    [RelayCommand]
    private void Replace()
    {
        if (string.IsNullOrEmpty(FindText)) return;
        var cmp = MatchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var (searchFrom, searchLen) = GetSearchRange();
        if (searchFrom + searchLen > EditorText.Length) searchLen = EditorText.Length - searchFrom;
        var searchText = EditorText.Substring(searchFrom, searchLen);
        var idx = searchText.IndexOf(FindText, 0, cmp);
        if (idx < 0) { MessageBox.Show("Texto não encontrado.", "Substituir", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        var absIdx = searchFrom + idx;
        EditorText = EditorText.Remove(absIdx, FindText.Length).Insert(absIdx, ReplaceText);
        _findStartIndex = idx + ReplaceText.Length;
        FindNext();
    }

    [RelayCommand]
    private void ReplaceAll()
    {
        if (string.IsNullOrEmpty(FindText)) return;
        var (searchFrom, searchLen) = GetSearchRange();
        if (searchFrom + searchLen > EditorText.Length) searchLen = EditorText.Length - searchFrom;
        var searchText = EditorText.Substring(searchFrom, searchLen);
        int count; string replaced;
        if (MatchCase)
        {
            count = (searchText.Length - searchText.Replace(FindText, string.Empty).Length) / FindText.Length;
            replaced = searchText.Replace(FindText, ReplaceText);
        }
        else
        {
            count = Regex.Matches(searchText, Regex.Escape(FindText), RegexOptions.IgnoreCase).Count;
            replaced = Regex.Replace(searchText, Regex.Escape(FindText), ReplaceText.Replace("$", "$$"), RegexOptions.IgnoreCase);
        }
        EditorText = EditorText.Remove(searchFrom, searchLen).Insert(searchFrom, replaced);
        if (ReplaceInSelection) SelectTextRequested?.Invoke(searchFrom, replaced.Length);
        MessageBox.Show($"{count} substituição(ões) realizada(s).", "Substituir Tudo", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    private void InsertMarkdown(string syntax)
    {
        var sep = syntax.IndexOf('|');
        InsertMarkdownRequested?.Invoke(sep >= 0 ? syntax[..sep] : syntax, sep >= 0 ? syntax[(sep + 1)..] : syntax);
    }

    [RelayCommand]
    private async Task ExportHtml()
    {
        if (string.IsNullOrEmpty(_lastBodyHtml)) { MessageBox.Show("Nenhum arquivo aberto para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        var dialog = new SaveFileDialog { Filter = "HTML files (*.html)|*.html", FileName = Path.GetFileNameWithoutExtension(CurrentFileName) + ".html", Title = "Exportar HTML" };
        if (dialog.ShowDialog() != true) return;
        IsBusy = true;
        try { await _exportService.ExportHtmlAsync(_lastBodyHtml, IsDarkTheme, dialog.FileName); MessageBox.Show("HTML exportado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information); }
        catch (Exception ex) { Debug.WriteLine(ex); MessageBox.Show($"Erro ao exportar HTML:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ExportPdf()
    {
        if (string.IsNullOrEmpty(_lastBodyHtml)) { MessageBox.Show("Nenhum arquivo aberto para exportar.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        var dialog = new SaveFileDialog { Filter = "PDF files (*.pdf)|*.pdf", FileName = Path.GetFileNameWithoutExtension(CurrentFileName) + ".pdf", Title = "Exportar PDF" };
        if (dialog.ShowDialog() != true) return;
        IsBusy = true;
        try { if (ExportPdfHandler is not null) await ExportPdfHandler(dialog.FileName); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void TocNavigate(TocItem item) => ScrollToAnchorRequested?.Invoke(item.AnchorId);

    internal void OpenMarkdownFile(string path)
    {
        if (!CheckUnsavedChanges()) return;

        try
        {
            var content = File.ReadAllText(path);
            _currentFilePath = path;
            EditorText = content;
            var bodyHtml = _markdownService.RenderToHtml(content);
            CurrentFileName = Path.GetFileName(path);
            _lastBodyHtml = bodyHtml;
            HasUnsavedChanges = false;
            UpdateToc(bodyHtml);
            RenderedHtml = BuildPage(bodyHtml);
            UpdateCounts();
            _recentFilesService.Add(path);
            RefreshRecentFiles();
            OnPropertyChanged(nameof(HasFile));
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MessageBox.Show($"Erro ao abrir o arquivo:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DoSave()
    {
        try { File.WriteAllText(_currentFilePath, EditorText); HasUnsavedChanges = false; }
        catch (Exception ex) { Debug.WriteLine(ex); MessageBox.Show($"Erro ao salvar:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void UpdateToc(string bodyHtml)
    {
        TocItems.Clear();
        foreach (var item in TocBuilder.Build(bodyHtml)) TocItems.Add(item);
    }

    private void UpdateCounts()
    {
        CharCount = EditorText.Length;
        LineCount = EditorText.Length > 0 ? EditorText.Count(c => c == '\n') + 1 : 0;
        WordCount = string.IsNullOrWhiteSpace(EditorText) ? 0 : Regex.Matches(EditorText.Trim(), @"\S+").Count;
    }

    private void RefreshRecentFiles()
    {
        RecentFiles.Clear();
        foreach (var f in _recentFilesService.GetAll()) RecentFiles.Add(f);
    }

    internal string BuildPage(string bodyHtml)
    {
        var theme = IsDarkTheme ? "dark" : "light";
        var hlCss = IsDarkTheme ? "atom-one-dark.min.css" : "atom-one-light.min.css";
        return string.Concat("<!DOCTYPE html><html><head><meta charset=\"utf-8\">",
            $"<link rel=\"stylesheet\" href=\"http://assets.markview/themes/{theme}.css\">",
            $"<link rel=\"stylesheet\" href=\"http://assets.markview/highlight/{hlCss}\">",
            $"</head><body>{bodyHtml}",
            "<script src=\"http://assets.markview/highlight/highlight.min.js\"></script>",
            "<script>hljs.highlightAll();</script></body></html>");
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
                if (settings is not null)
                {
                    IsDarkTheme = settings.IsDarkTheme;
                    LayoutMode = settings.LayoutMode;
                    IsAutoSaveEnabled = settings.IsAutoSaveEnabled;
                    IsLineNumbersVisible = settings.IsLineNumbersVisible;
                    _settingsLoaded = true;
                    return;
                }
            }
        }
        catch (Exception ex) { Debug.WriteLine($"LoadSettings: {ex.Message}"); }
        IsDarkTheme = ThemeHelper.IsWindowsDarkTheme();
        _settingsLoaded = true;
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(
                new AppSettings { IsDarkTheme = IsDarkTheme, LayoutMode = LayoutMode, IsAutoSaveEnabled = IsAutoSaveEnabled, IsLineNumbersVisible = IsLineNumbersVisible },
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { Debug.WriteLine($"SaveSettings: {ex.Message}"); }
    }
}