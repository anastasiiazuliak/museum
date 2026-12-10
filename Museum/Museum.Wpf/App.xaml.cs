using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Museum.Data.Interfaces;
using Museum.Data.Managers;
using Museum.Data.Models;
using Museum.Data.Repositories;
using Museum.Infrastructure;
using Museum.ViewModels;
using Museum.Views;

namespace Museum;

public partial class App : Application
{
    private ServiceProvider? _services;
    private ILogger<App>? _logger;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        try
        {
            _services = BuildServices(AppContext.BaseDirectory);
            _logger = _services.GetRequiredService<ILogger<App>>();
            _logger.LogInformation("Застосунок «Музей» запущено.");
            var legacyHalls = new JsonRepository<Hall, Guid>(Path.Combine(AppContext.BaseDirectory, "Data", "legacy-halls.json"));
            await _services.GetRequiredService<HallManager>().RestoreLegacyHallsAsync(await legacyHalls.GetAllAsync());
            await _services.GetRequiredService<CatalogViewModel>().InitializeAsync();
            MainWindow = _services.GetRequiredService<MainWindow>();
            MainWindow.Show();
        }
        catch (Exception ex)
        {
            HandleCriticalError(ex, "Не вдалося запустити музейний каталог");
        }
    }

    internal static ServiceProvider BuildServices(string basePath)
    {
        ServiceCollection services = new();
        services.AddSingleton(new FileLoggerProvider(Path.Combine(basePath, "logs", "museum.log")));
        services.AddSingleton<ILoggerProvider>(provider => provider.GetRequiredService<FileLoggerProvider>());
        services.AddLogging();
        services.AddSingleton(_ => MuseumStorage.Open(Path.Combine(basePath, "appsettings.json")));
        services.AddSingleton<IRepository<Exhibit, int>>(provider => provider.GetRequiredService<MuseumStorage>().Repository);
        services.AddSingleton<IRepository<Hall, Guid>>(provider => provider.GetRequiredService<MuseumStorage>().Halls);
        services.AddSingleton<ExhibitManager>();
        services.AddSingleton<HallManager>();
        services.AddSingleton<CatalogDialogs>();
        services.AddSingleton<CatalogViewModel>();
        services.AddSingleton<MainWindow>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        HandleCriticalError(e.Exception, "Критична помилка застосунку");
    }

    private void HandleCriticalError(Exception exception, string title)
    {
        _logger?.LogCritical(exception, "{Title}", title);
        MessageBox.Show(exception.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        Shutdown(1);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _logger?.LogInformation("Застосунок завершено з кодом {ExitCode}.", e.ApplicationExitCode);
        _services?.Dispose();
        base.OnExit(e);
    }
}
