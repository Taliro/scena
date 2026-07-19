using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Scena.AgentControl.Launching;
using Scena.Desktop.Bootstrap;
using Scena.Desktop.Diagnostics;
using Scena.Desktop.Localization;
using Scena.Desktop.Shell.ShortcutRouting;
using Scena.Desktop.Shell;
using Scena.Desktop.Tray;

namespace Scena.Desktop;

public partial class App : Application, IDisposable
{
    private ServiceProvider? _services;
    private readonly CrashReporter _crashReporter = new();
    private MainWindow? _window;
    private ITrayLifecycle? _trayLifecycle;
    private IAgentProcessLauncher? _agentProcessLauncher;
    private IGlobalShortcutCoordinator? _globalShortcutCoordinator;
    private bool _quitStarted;
    private bool _disposed;

    public App()
    {
        UnhandledException += OnUnhandledException;
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            ServiceProvider services = InitializeServices();
            _window = services.GetRequiredService<MainWindow>();
            _trayLifecycle = services.GetRequiredService<ITrayLifecycle>();
            _agentProcessLauncher = services.GetRequiredService<IAgentProcessLauncher>();
            _globalShortcutCoordinator = services.GetRequiredService<IGlobalShortcutCoordinator>();
            _trayLifecycle.QuitRequested += OnQuitRequested;
            _window.Closed += OnWindowClosed;
            _window.Activate();
            _trayLifecycle.Attach(_window);
        }
        catch (Exception error)
        {
            _crashReporter.Report("Application launch", error);
            throw;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_trayLifecycle is not null)
        {
            _trayLifecycle.QuitRequested -= OnQuitRequested;
            _trayLifecycle.BeginShutdown();
        }

        _services?.Dispose();
        UnhandledException -= OnUnhandledException;
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "This is the top-level native tray event boundary.")]
    private async void OnQuitRequested(object? sender, EventArgs args)
    {
        if (_quitStarted)
        {
            return;
        }

        _quitStarted = true;
        await Task.Yield();
        _trayLifecycle?.BeginShutdown();

        try
        {
            if (_globalShortcutCoordinator is not null)
            {
                await _globalShortcutCoordinator.ShutdownAsync();
            }
        }
        catch (Exception)
        {
            // A stale user window must not prevent Scena's owned processes from stopping.
        }

        try
        {
            if (_agentProcessLauncher is not null)
            {
                await _agentProcessLauncher.StopOwnedAsync();
            }
        }
        catch (Exception)
        {
            // Disposal performs a final best-effort process-tree termination.
        }
        finally
        {
            _window?.Close();
            Dispose();
        }
    }

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        if (_window is not null)
        {
            _window.Closed -= OnWindowClosed;
            _window = null;
        }

        Dispose();
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs args)
    {
        _crashReporter.Report("WinUI unhandled exception", args.Exception);
    }

    private ServiceProvider InitializeServices()
    {
        if (_services is not null)
        {
            return _services;
        }

        LanguageResourceLoader resourceLoader = new(new SupportedLanguageResolver());
        resourceLoader.Load(Resources, CultureInfo.CurrentUICulture);
        _services = ScenaCompositionRoot.Build(new ResourceTextLocalizer(Resources));
        return _services;
    }
}
