using MarkViewAfix.Models;
using MarkViewAfix.ViewModels;
using Microsoft.Web.WebView2.Core;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MarkViewAfix.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _tocVisible = true;
    private bool _webViewReady;
    private ScrollViewer? _editorScrollViewer;
    private ScrollViewer? _lineNumScrollViewer;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.ScrollToAnchorRequested += OnScrollToAnchorRequested;
        _viewModel.InsertMarkdownRequested += OnInsertMarkdownRequested;
        _viewModel.FocusEditorRequested += OnFocusEditorRequested;
        _viewModel.LayoutModeChanged += OnLayoutModeChanged;
        _viewModel.ZenModeChanged += OnZenModeChanged;
        _viewModel.ExportPdfHandler = HandleExportPdf;
        _viewModel.GetSelectionHandler = () => (EditorTextBox.SelectionStart, EditorTextBox.SelectionLength);
        WebView.EnsureCoreWebView2Async();
        UpdateLayout(_viewModel.LayoutMode);
        ApplyLineNumbersVisibility(_viewModel.IsLineNumbersVisible);
    }

    // --- Layout management ---

    private void UpdateLayout(LayoutMode mode)
    {
        switch (mode)
        {
            case LayoutMode.ReaderOnly:
                EditorColumn.Width = new GridLength(0);
                PreviewSplitterColumn.Width = new GridLength(0);
                PreviewColumn.Width = new GridLength(1, GridUnitType.Star);
                break;
            case LayoutMode.EditorOnly:
                EditorColumn.Width = new GridLength(1, GridUnitType.Star);
                PreviewSplitterColumn.Width = new GridLength(0);
                PreviewColumn.Width = new GridLength(0);
                break;
            case LayoutMode.Split:
                EditorColumn.Width = new GridLength(1, GridUnitType.Star);
                PreviewSplitterColumn.Width = new GridLength(4);
                PreviewColumn.Width = new GridLength(1, GridUnitType.Star);
                break;
        }
    }

    private void OnLayoutModeChanged(LayoutMode mode) => UpdateLayout(mode);

    private void OnZenModeChanged(bool zenMode)
    {
        if (zenMode)
        {
            TocColumn.Width = new GridLength(0);
            TocSplitterColumn.Width = new GridLength(0);
            ToolBarRow.Height = new GridLength(0);
            EditorColumn.Width = new GridLength(1, GridUnitType.Star);
            PreviewSplitterColumn.Width = new GridLength(0);
            PreviewColumn.Width = new GridLength(0);
            EditorTextBox.Padding = new Thickness(80, 40, 80, 40);
        }
        else
        {
            TocColumn.Width = _tocVisible ? new GridLength(220) : new GridLength(0);
            TocSplitterColumn.Width = new GridLength(4);
            ToolBarRow.Height = GridLength.Auto;
            EditorTextBox.Padding = new Thickness(16, 12, 16, 12);
            UpdateLayout(_viewModel.LayoutMode);
        }
    }

    // --- Line numbers ---

    private void ApplyLineNumbersVisibility(bool visible)
    {
        if (visible)
        {
            EditorTextBox.TextWrapping = TextWrapping.NoWrap;
            ScrollViewer.SetHorizontalScrollBarVisibility(EditorTextBox, ScrollBarVisibility.Auto);
            UpdateLineNumbers();
            var digitCount = Math.Max(2, _viewModel.LineCount.ToString().Length);
            LineNumColumn.Width = new GridLength(digitCount * 10 + 16);
        }
        else
        {
            EditorTextBox.TextWrapping = TextWrapping.Wrap;
            ScrollViewer.SetHorizontalScrollBarVisibility(EditorTextBox, ScrollBarVisibility.Disabled);
            LineNumColumn.Width = new GridLength(0);
        }
    }

    private void UpdateLineNumbers()
    {
        if (!_viewModel.IsLineNumbersVisible) return;
        var count = Math.Max(1, _viewModel.LineCount);
        var digitCount = Math.Max(2, count.ToString().Length);
        LineNumColumn.Width = new GridLength(digitCount * 10 + 16);
        LineNumbersBox.Text = string.Join("\n", Enumerable.Range(1, count));
    }

    private void EditorTextBox_Loaded(object sender, RoutedEventArgs e)
    {
        _editorScrollViewer = FindScrollViewer(EditorTextBox);
        _lineNumScrollViewer = FindScrollViewer(LineNumbersBox);
        if (_editorScrollViewer is not null)
            _editorScrollViewer.ScrollChanged += OnEditorScrollChanged;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject parent)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is ScrollViewer sv) return sv;
            var result = FindScrollViewer(child);
            if (result != null) return result;
        }
        return null;
    }

    private void OnEditorScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (_viewModel.IsLineNumbersVisible && _lineNumScrollViewer is not null)
            _lineNumScrollViewer.ScrollToVerticalOffset(e.VerticalOffset);
    }

    // --- ViewModel event/property handlers ---

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.RenderedHtml):
                if (_webViewReady) WebView.NavigateToString(_viewModel.RenderedHtml);
                break;
            case nameof(MainViewModel.IsLineNumbersVisible):
                ApplyLineNumbersVisibility(_viewModel.IsLineNumbersVisible);
                break;
            case nameof(MainViewModel.LineCount):
                UpdateLineNumbers();
                break;
        }
    }

    private void OnScrollToAnchorRequested(string anchorId)
    {
        if (!_webViewReady) return;
        _ = WebView.CoreWebView2.ExecuteScriptAsync(
            $"document.getElementById('{anchorId}')?.scrollIntoView({{behavior:'smooth'}})");
    }

    private void OnInsertMarkdownRequested(string before, string after)
    {
        var tb = EditorTextBox;
        tb.Focus();
        var selStart = tb.SelectionStart;
        var selLen = tb.SelectionLength;
        var selected = tb.SelectedText;
        var insertion = before + selected + after;
        tb.Text = tb.Text.Remove(selStart, selLen).Insert(selStart, insertion);
        if (selLen > 0)
            tb.Select(selStart + before.Length, selLen);
        else
            tb.CaretIndex = selStart + before.Length;
    }

    private void OnFocusEditorRequested()
    {
        if (FindTextBox?.IsVisible == true) FindTextBox.Focus();
        else EditorTextBox.Focus();
    }

    // --- Smart Autopairing ---

    private static readonly Dictionary<char, char> _pairs = new()
    {
        { '(', ')' }, { '[', ']' }, { '{', '}' }, { '"', '"' }, { '`', '`' }
    };

    private void EditorTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (e.Text.Length != 1) return;
        var ch = e.Text[0];
        if (!_pairs.TryGetValue(ch, out var closing)) return;

        var tb = EditorTextBox;
        var caret = tb.CaretIndex;
        var selLen = tb.SelectionLength;

        if (selLen > 0)
        {
            var selStart = tb.SelectionStart;
            var selected = tb.SelectedText;
            tb.Text = tb.Text.Remove(selStart, selLen).Insert(selStart, ch + selected + closing.ToString());
            tb.Select(selStart + 1, selLen);
        }
        else
        {
            tb.Text = tb.Text.Insert(caret, closing.ToString());
            tb.CaretIndex = caret;
        }
    }

    private void EditorTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var tb = EditorTextBox;
        if (e.Key == Key.Tab)
        {
            e.Handled = true;
            var caret = tb.SelectionStart;
            tb.Text = tb.Text.Remove(caret, tb.SelectionLength).Insert(caret, "    ");
            tb.CaretIndex = caret + 4;
        }
    }

    // --- Window keyboard handler ---

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (_viewModel.IsFindReplaceVisible) { _viewModel.CloseFindReplaceCommand.Execute(null); e.Handled = true; }
            else if (_viewModel.IsZenMode) { _viewModel.ToggleZenModeCommand.Execute(null); e.Handled = true; }
        }
    }

    // --- PDF export ---

    private async Task HandleExportPdf(string outputPath)
    {
        try
        {
            var settings = WebView.CoreWebView2.Environment.CreatePrintSettings();
            settings.PageWidth = 8.27;
            settings.PageHeight = 11.69;
            settings.MarginTop = 0.98;
            settings.MarginBottom = 0.98;
            settings.MarginLeft = 0.98;
            settings.MarginRight = 0.98;
            settings.ShouldPrintHeaderAndFooter = false;
            settings.ShouldPrintBackgrounds = true;
            await WebView.CoreWebView2.PrintToPdfAsync(outputPath, settings);
            MessageBox.Show("PDF exportado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MessageBox.Show($"Erro ao exportar PDF:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // --- DragDrop ---

    private void Window_DragEnter(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            DragDropOverlay.Visibility = Visibility.Visible;
            e.Handled = true;
        }
    }

    private void DragDropOverlay_DragLeave(object sender, DragEventArgs e)
    {
        DragDropOverlay.Visibility = Visibility.Collapsed;
        e.Handled = true;
    }

    private void DragDropOverlay_Drop(object sender, DragEventArgs e)
    {
        DragDropOverlay.Visibility = Visibility.Collapsed;
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            var mdFile = files.FirstOrDefault(f => f.EndsWith(".md", StringComparison.OrdinalIgnoreCase));
            if (mdFile is not null) _viewModel.OpenMarkdownFile(mdFile);
        }
        e.Handled = true;
    }

    // --- WebView2 init ---

    private void WebView_CoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            Debug.WriteLine($"WebView2 init failed: {e.InitializationException}");
            MessageBox.Show(
                "O Microsoft Edge WebView2 Runtime não está instalado.\n\n" +
                "Por favor, instale o WebView2 Runtime em:\n" +
                "https://developer.microsoft.com/microsoft-edge/webview2/",
                "WebView2 Não Encontrado",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Application.Current.Shutdown(1);
            return;
        }

        var assetsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
        WebView.CoreWebView2.SetVirtualHostNameToFolderMapping(
            "assets.markview", assetsPath, CoreWebView2HostResourceAccessKind.Allow);

        _webViewReady = true;

        if (!string.IsNullOrEmpty(_viewModel.RenderedHtml))
            WebView.NavigateToString(_viewModel.RenderedHtml);
        else
            WebView.NavigateToString("""
                <!DOCTYPE html>
                <html>
                <head><meta charset="utf-8">
                <style>
                  body{font-family:'Segoe UI',sans-serif;padding:2rem;color:#1a1a1a;background:#fff}
                  h1{border-bottom:1px solid #e0e0e0;padding-bottom:.3em}
                  code{background:#f4f4f4;padding:2px 6px;border-radius:4px}
                </style>
                </head>
                <body>
                <h1>MarkViewAfix</h1>
                <p>WebView2 inicializado. Use <strong>☰ Abrir</strong> para carregar um arquivo <code>.md</code>.</p>
                <p>Você também pode <strong>arrastar e soltar</strong> um arquivo <code>.md</code> aqui.</p>
                </body>
                </html>
                """);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_viewModel.CheckUnsavedChanges())
        {
            e.Cancel = true;
        }
        else
        {
            base.OnClosing(e);
        }
    }

    private void ToggleToc_Click(object sender, RoutedEventArgs e)
    {
        _tocVisible = !_tocVisible;
        TocColumn.Width = _tocVisible ? new GridLength(220) : new GridLength(0);
        TocToggleButton.Content = _tocVisible ? "◄ Recolher" : "► Expandir";
    }
}
