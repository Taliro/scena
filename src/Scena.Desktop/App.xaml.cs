using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Scena.AgentControl.Launching;
using Scena.Desktop.Bootstrap;
using Scena.Desktop.Diagnostics;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Localization;
using Scena.Desktop.Shell.ShortcutRouting;
using Scena.Desktop.Shell;
using Scena.Desktop.Tray;
using Scena.Desktop.Updates.Coordination;
using Scena.Desktop.WorkspaceExecution.Transitions;

namespace Scena.Desktop;

public partial class App : Application, IDisposable
{
    private ServiceProvider? _services;
    private readonly CrashReporter _crashReporter = new();
    private MainWindow? _window;
    private ITrayLifecycle? _trayLifecycle;
    private IAgentProcessLauncher? _agentProcessLauncher;
    private IGlobalShortcutCoordinator? _globalShortcutCoordinator;
    private IWorkspaceWindowTransition? _workspaceWindowTransition;
    private IDiagnosticLogger? _log;
    private IActivityLogger? _activity;
    private readonly CancellationTokenSource _lifetime = new();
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
            _workspaceWindowTransition = services.GetRequiredService<IWorkspaceWindowTransition>();
            _log = services.GetRequiredService<IDiagnosticLogger>();
            _activity = services.GetRequiredService<IActivityLogger>();
            _log.Info(
                $"Scena started. Version={typeof(App).Assembly.GetName().Version}; " +
                $"process={Environment.ProcessId}; culture={CultureInfo.CurrentUICulture.Name}.");
            _activity.Record("Start Scena", $"process={Environment.ProcessId}.");
            _trayLifecycle.QuitRequested += OnQuitRequested;
            _window.Closed += OnWindowClosed;
            _window.Activate();
            _trayLifecycle.Attach(_window);
            _ = RunAutomaticUpdateAsync(
                services.GetRequiredService<IAutoUpdateCoordinator>(),
                _lifetime.Token);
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

        _lifetime.Cancel();
        _services?.Dispose();
        _lifetime.Dispose();
        UnhandledException -= OnUnhandledException;
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "This is the top-level native tray event boundary.")]
    private async void OnQuitRequested(object? sender, EventArgs args)
    {
        await ShutdownAsync("Quit requested from the notification-area lifecycle.");
    }

    private async Task ShutdownAsync(string activityDetails)
    {
        if (_quitStarted)
        {
            return;
        }

        _quitStarted = true;
        _activity?.Record("Quit Scena", activityDetails);
        _log?.Info("Scena shutdown started.");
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
            if (_workspaceWindowTransition is not null)
            {
                await _workspaceWindowTransition.RestoreAllAsync();
            }
        }
        catch (Exception)
        {
            // A stale workspace window must not prevent owned processes from stopping.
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

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "An unavailable update service must never prevent Scena from starting.")]
    private async Task RunAutomaticUpdateAsync(
        IAutoUpdateCoordinator autoUpdateCoordinator,
        CancellationToken cancellationToken)
    {
        try
        {
            if (await autoUpdateCoordinator.RunAsync(cancellationToken))
            {
                await ShutdownAsync("A verified update installer was started with user consent.");
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal application shutdown while a network request is still active.
        }
        catch (Exception error)
        {
            _log?.Failure("Automatic update check failed; Scena will continue with the installed version.", error);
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
