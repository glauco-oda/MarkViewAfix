using MarkViewAfix.Services;
using MarkViewAfix.ViewModels;
using MarkViewAfix.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Windows;

namespace MarkViewAfix;

public partial class App : Application
{
    private readonly ServiceProvider _serviceProvider;

    public App()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMarkdownService, MarkdownService>();
        services.AddSingleton<IRecentFilesService, RecentFilesService>();
        services.AddSingleton<IExportService, ExportService>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
        _serviceProvider = services.BuildServiceProvider();

        DispatcherUnhandledException += (_, args) =>
        {
            Debug.WriteLine(args.Exception);
            var fullMessage = args.Exception.Message;
            var ex = args.Exception.InnerException;
            while (ex != null)
            {
                fullMessage += $"\n\nInner Exception:\n{ex.Message}";
                ex = ex.InnerException;
            }
            MessageBox.Show($"Erro inesperado:\n{fullMessage}\n\nStack:\n{args.Exception.StackTrace}", "Erro",
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _serviceProvider.GetRequiredService<MainWindow>().Show();
    }
}
