using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MarkViewAfix.Services;
using Microsoft.Win32;
using System;
using System.IO;

namespace MarkViewAfix.ViewModels;

public partial class DiffViewModel : BaseViewModel
{
    private readonly IDiffService _diffService;

    public DiffViewModel(IDiffService diffService)
    {
        _diffService = diffService;
        IsDarkTheme = true; // Padrão
    }

    [ObservableProperty]
    private string _originalFilePath = string.Empty;

    [ObservableProperty]
    private string _newFilePath = string.Empty;

    [ObservableProperty]
    private string _renderedHtml = string.Empty;

    public bool IsEmpty => string.IsNullOrEmpty(RenderedHtml);

    [ObservableProperty]
    private int _totalDiffs = 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextDiffCommand))]
    [NotifyCanExecuteChangedFor(nameof(PrevDiffCommand))]
    private int _currentDiffIndex = 0;

    [ObservableProperty]
    private bool _isDarkTheme;

    public string WindowTitle
    {
        get
        {
            if (string.IsNullOrEmpty(OriginalFilePath) && string.IsNullOrEmpty(NewFilePath))
                return "Comparar Arquivos — MarkViewAfix";
            var a = string.IsNullOrEmpty(OriginalFilePath) ? "—" : System.IO.Path.GetFileName(OriginalFilePath);
            var b = string.IsNullOrEmpty(NewFilePath)      ? "—" : System.IO.Path.GetFileName(NewFilePath);
            return $"{a}  ↔  {b}  —  MarkViewAfix";
        }
    }

    partial void OnRenderedHtmlChanged(string value) => OnPropertyChanged(nameof(IsEmpty));
    partial void OnOriginalFilePathChanged(string value) => OnPropertyChanged(nameof(WindowTitle));
    partial void OnNewFilePathChanged(string value) => OnPropertyChanged(nameof(WindowTitle));
    partial void OnIsDarkThemeChanged(bool value) => Compare();

    [RelayCommand]
    private void SelectOriginalFile()
    {
        var dlg = new OpenFileDialog { Filter = "Text Files|*.md;*.txt;*.json;*.xml;*.cs|All Files|*.*" };
        if (dlg.ShowDialog() == true)
        {
            OriginalFilePath = dlg.FileName;
            Compare();
        }
    }

    [RelayCommand]
    private void SelectNewFile()
    {
        var dlg = new OpenFileDialog { Filter = "Text Files|*.md;*.txt;*.json;*.xml;*.cs|All Files|*.*" };
        if (dlg.ShowDialog() == true)
        {
            NewFilePath = dlg.FileName;
            Compare();
        }
    }

    [RelayCommand]
    private void Compare()
    {
        if (string.IsNullOrWhiteSpace(OriginalFilePath) || string.IsNullOrWhiteSpace(NewFilePath))
            return;

        if (!File.Exists(OriginalFilePath) || !File.Exists(NewFilePath))
            return;

        try
        {
            var oldText = File.ReadAllText(OriginalFilePath);
            var newText = File.ReadAllText(NewFilePath);

            RenderedHtml = _diffService.GenerateDiffHtml(oldText, newText, IsDarkTheme);
            
            CurrentDiffIndex = 0; 
            TotalDiffs = 0;
            
            NextDiffCommand.NotifyCanExecuteChanged();
            PrevDiffCommand.NotifyCanExecuteChanged();
        }
        catch (Exception)
        {
            // Ignorar por enquanto
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void NextDiff()
    {
        if (CurrentDiffIndex < TotalDiffs)
        {
            CurrentDiffIndex++;
            RequestNavigateToDiff?.Invoke(this, CurrentDiffIndex);
        }
    }

    private bool CanGoNext() => TotalDiffs > 0 && CurrentDiffIndex < TotalDiffs;

    [RelayCommand(CanExecute = nameof(CanGoPrev))]
    private void PrevDiff()
    {
        if (CurrentDiffIndex > 1)
        {
            CurrentDiffIndex--;
            RequestNavigateToDiff?.Invoke(this, CurrentDiffIndex);
        }
    }

    private bool CanGoPrev() => TotalDiffs > 0 && CurrentDiffIndex > 1;

    public event EventHandler<int>? RequestNavigateToDiff;

    public void SetTotalDiffs(int count)
    {
        TotalDiffs = count;
        if (TotalDiffs > 0)
        {
            CurrentDiffIndex = 1;
            RequestNavigateToDiff?.Invoke(this, CurrentDiffIndex);
        }
        NextDiffCommand.NotifyCanExecuteChanged();
        PrevDiffCommand.NotifyCanExecuteChanged();
    }
}
