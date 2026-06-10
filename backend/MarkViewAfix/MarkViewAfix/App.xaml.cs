using MarkViewAfix.Services;
using MarkViewAfix.ViewModels;
using MarkViewAfix.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Windows;

namespace MarkViewAfix;

public partial class App : Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    public App()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMarkdownService, MarkdownService>();
        services.AddSingleton<IRecentFilesService, RecentFilesService>();
        services.AddSingleton<IExportService, ExportService>();
        
        services.AddSingleton<IDiffService, DiffService>();
        services.AddTransient<DiffViewModel>();
        services.AddTransient<DiffWindow>();
        
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
        
        ServiceProvider = services.BuildServiceProvider();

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
        var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();

        if (e.Args.Length > 0)
        {
            var filePath = e.Args[0].Trim('"', ' ');
            if (System.IO.File.Exists(filePath) && filePath.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            {
                var mainVm = ServiceProvider.GetRequiredService<MainViewModel>();
                mainVm.OpenMarkdownFile(filePath);
            }
        }
    }
}
