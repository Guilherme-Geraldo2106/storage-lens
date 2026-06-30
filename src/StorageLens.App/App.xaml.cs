using System.Globalization;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StorageLens.App.ViewModels;
using StorageLens.Core.Abstractions;
using StorageLens.Core.Services;
using StorageLens.Windows.Services;

namespace StorageLens.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("pt-BR");
        CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("pt-BR");

        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        DispatcherUnhandledException += (_, args) =>
        {
            var logger = Services.GetService<ILogger<App>>();
            logger?.LogError(args.Exception, "Exceção não tratada na interface");
            MessageBox.Show(
                $"Ocorreu um erro inesperado:\n{args.Exception.Message}",
                "Storage Lens",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        var mainWindow = Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder => builder.AddDebug().SetMinimumLevel(LogLevel.Information));

        services.AddSingleton<IReparsePointDetector, ReparsePointDetector>();
        services.AddSingleton<IStorageScanner, StorageScanner>();
        services.AddSingleton<IDriveInfoService, DriveInfoService>();
        services.AddSingleton<IFileDeletionService, FileDeletionService>();
        services.AddSingleton<IExplorerService, ExplorerService>();

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
    }
}
