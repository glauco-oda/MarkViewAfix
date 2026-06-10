using MarkViewAfix.ViewModels;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using System.Text.Json;

namespace MarkViewAfix.Views;

public partial class DiffWindow : Window
{
    private DiffViewModel ViewModel => (DiffViewModel)DataContext;
    private bool _webViewReady;

    public DiffWindow(DiffViewModel viewModel, MainViewModel mainViewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.IsDarkTheme = mainViewModel.IsDarkTheme;
        viewModel.PropertyChanged += ViewModel_PropertyChanged;
        viewModel.RequestNavigateToDiff += ViewModel_RequestNavigateToDiff;
        Closed += (_, _) =>
        {
            viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            viewModel.RequestNavigateToDiff -= ViewModel_RequestNavigateToDiff;
        };
        _ = DiffWebView.EnsureCoreWebView2Async(null);
    }

    public void PreloadFile(string filePath)
    {
        if (string.IsNullOrEmpty(ViewModel.OriginalFilePath))
            ViewModel.OriginalFilePath = filePath;
    }

    private void DiffWebView_CoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
    {
        if (!e.IsSuccess) return;
        DiffWebView.CoreWebView2.WebMessageReceived += CoreWebView2_WebMessageReceived;
        _webViewReady = true;
        UpdateHtml();
    }

    private void CoreWebView2_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var json = e.TryGetWebMessageAsString();
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("type", out var t) && t.GetString() == "TotalDiffs" &&
                doc.RootElement.TryGetProperty("count", out var c))
            {
                var total = c.GetInt32();
                Dispatcher.Invoke(() => ViewModel.SetTotalDiffs(total));
            }
        }
        catch (Exception ex) { Debug.WriteLine($"[DiffWindow] WebMessageReceived error: {ex.Message}"); }
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DiffViewModel.RenderedHtml))
            UpdateHtml();
    }

    private void UpdateHtml()
    {
        if (_webViewReady && !string.IsNullOrEmpty(ViewModel.RenderedHtml))
            DiffWebView.NavigateToString(ViewModel.RenderedHtml);
    }

    private void ViewModel_RequestNavigateToDiff(object? sender, int index)
    {
        if (!_webViewReady) return;
        var msg = JsonSerializer.Serialize(new { type = "Navigate", index });
        DiffWebView.CoreWebView2.PostWebMessageAsString(msg);
    }

    private void DiffWindow_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        switch (e.Key)
        {
            case System.Windows.Input.Key.Escape:
                Close();
                e.Handled = true;
                break;
            case System.Windows.Input.Key.F7:
                if (ViewModel.PrevDiffCommand.CanExecute(null))
                    ViewModel.PrevDiffCommand.Execute(null);
                e.Handled = true;
                break;
            case System.Windows.Input.Key.F8:
                if (ViewModel.NextDiffCommand.CanExecute(null))
                    ViewModel.NextDiffCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }
}
