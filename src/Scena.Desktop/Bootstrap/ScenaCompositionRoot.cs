using Microsoft.Extensions.DependencyInjection;
using Scena.AgentControl.Access;
using Scena.AgentControl.Client;
using Scena.AgentControl.Codec;
using Scena.AgentControl.Launching;
using Scena.AgentControl.Launching.Availability;
using Scena.AgentControl.Launching.Processes;
using Scena.AgentControl.Launching.Processes.Lifetime;
using Scena.AgentControl.Session;
using Scena.Desktop.AdaptiveTracking;
using Scena.Desktop.AdaptiveTracking.Grouping;
using Scena.Desktop.AdaptiveTracking.Hooks;
using Scena.Desktop.AdaptiveTracking.Positioning;
using Scena.Desktop.AdaptiveTracking.Resizing;
using Scena.Desktop.AdaptiveTracking.Scheduling;
using Scena.Desktop.Discovery;
using Scena.Desktop.Discovery.Monitors;
using Scena.Desktop.Diagnostics.Logging;
using Scena.Desktop.Diagnostics.Logging.Files;
using Scena.Desktop.Diagnostics.Logging.Writers;
using Scena.Desktop.Interventions.Coordination;
using Scena.Desktop.Interventions.Hotkeys;
using Scena.Desktop.Interventions.Hotkeys.Mapping;
using Scena.Desktop.Interventions.Runtime;
using Scena.Desktop.Interventions.Runtime.Matching;
using Scena.Desktop.Interventions.Shortcuts;
using Scena.Desktop.LayoutEditor.Creation;
using Scena.Desktop.LayoutEditor.Mapping;
using Scena.Desktop.Localization;
using Scena.Desktop.Palette;
using Scena.Desktop.Programs.Capture;
using Scena.Desktop.Programs.Capture.Shell;
using Scena.Desktop.Programs.Capture.Strategies;
using Scena.Desktop.Programs.Launching;
using Scena.Desktop.Programs.Icons;
using Scena.Desktop.Programs.Selection;
using Scena.Desktop.Settings;
using Scena.Desktop.Settings.Startup;
using Scena.Desktop.Shell;
using Scena.Desktop.Shell.Execution;
using Scena.Desktop.Shell.Shortcuts;
using Scena.Desktop.Shell.ShortcutRouting;
using Scena.Desktop.Shell.Status;
using Scena.Desktop.Shell.Switcher;
using Scena.Desktop.Shell.Windowing;
using Scena.Desktop.Tray;
using Scena.Desktop.Tray.Icon;
using Scena.Desktop.Tray.Menu;
using Scena.Desktop.Tray.NotificationArea;
using Scena.Desktop.Workspace;
using Scena.Desktop.Workspace.Catalog;
using Scena.Desktop.Workspace.DragDrop;
using Scena.Desktop.Workspace.Editing;
using Scena.Desktop.Workspace.LayoutDesign;
using Scena.Desktop.Workspace.Interaction;
using Scena.Desktop.Workspace.Presentation;
using Scena.Desktop.Workspace.Sessions;
using Scena.Desktop.WorkflowExecution;
using Scena.Desktop.WorkflowExecution.Matching;
using Scena.Desktop.WorkflowExecution.Monitors;
using Scena.Desktop.WorkflowExecution.Planning;
using Scena.Desktop.WorkflowExecution.Projection;
using Scena.Desktop.WorkflowExecution.Resolution;
using Scena.Desktop.WorkflowExecution.Transitions;
using Scena.Layouts.Split.Resizing;
using Scena.Layouts.Presets;
using Scena.Workflows.Repository;
using Scena.Workflows.Repository.Json;
using Scena.Workflows.Repository.Paths;

namespace Scena.Desktop.Bootstrap;

public static class ScenaCompositionRoot
{
    public static ServiceProvider Build(ITextLocalizer textLocalizer)
    {
        ArgumentNullException.ThrowIfNull(textLocalizer);
        ServiceCollection services = new();

        services.AddSingleton(textLocalizer);
        services.AddSingleton<ILogFileWriter, QueuedLogFileWriter>();
        services.AddSingleton<IDiagnosticLogger, DiagnosticLogger>();
        services.AddSingleton<IActivityLogger, ActivityLogger>();
        services.AddSingleton<IAgentProtocolCodec, JsonLineAgentProtocolCodec>();
        services.AddSingleton<NamedPipeAgentClient>();
        services.AddSingleton<IAgentHealthProbe, AgentHealthProbe>();
        services.AddSingleton<IDesktopSnapshotReader, DesktopSnapshotReader>();
        services.AddSingleton<IWindowActivator, WindowActivator>();
        services.AddSingleton<IWindowMover, WindowMover>();
        services.AddSingleton<IWindowVisibility, WindowVisibility>();
        services.AddSingleton<IAgentAvailabilityProbe, NamedPipeAgentAvailabilityProbe>();
        services.AddSingleton<IAgentProcessLifetimeGuard, WindowsJobAgentProcessLifetimeGuard>();
        services.AddSingleton<IAgentProcessSupervisor, AgentProcessSupervisor>();
        services.AddSingleton<IAgentProcessLauncher, AgentProcessLauncher>();
        services.AddSingleton<IAgentSession, AgentSession>();
        services.AddSingleton<IProgramIconProvider, WindowsProgramIconProvider>();
        services.AddSingleton<IShellWindowLocationResolver, ComShellWindowLocationResolver>();
        services.AddSingleton<IObservedProgramCaptureStrategy, FileExplorerProgramCaptureStrategy>();
        services.AddSingleton<IObservedProgramCapture, CompositeObservedProgramCapture>();
        services.AddSingleton<IObservedWindowMapper, ObservedWindowMapper>();
        services.AddSingleton<IMonitorPresentationMapper, MonitorPresentationMapper>();
        services.AddSingleton<ObservedWindowsViewModel>();
        services.AddSingleton<IObservedWindowSource>(provider => provider.GetRequiredService<ObservedWindowsViewModel>());
        services.AddSingleton<IObservedMonitorSource>(provider => provider.GetRequiredService<ObservedWindowsViewModel>());
        services.AddSingleton<IWorkflowStoragePath>(_ => new FixedWorkflowStoragePath(GetWorkflowFilePath()));
        services.AddSingleton<IWorkflowRepository>(provider => new JsonWorkflowRepository(
            provider.GetRequiredService<IWorkflowStoragePath>()));
        services.AddSingleton<IKeyboardShortcutParser, KeyboardShortcutParser>();
        services.AddSingleton<IShortcutKeyMapper, WindowsShortcutKeyMapper>();
        services.AddSingleton<IGlobalHotkeyRegistry, Win32GlobalHotkeyRegistry>();
        services.AddSingleton<IInterventionController, InterventionController>();
        services.AddSingleton<IInterventionWindowMatchStrategy, InterventionWindowMatchStrategy>();
        services.AddSingleton<IInterventionCoordinator, InterventionCoordinator>();
        services.AddSingleton<IGlobalShortcutCoordinator, GlobalShortcutCoordinator>();
        services.AddSingleton<IWorkflowEditorFactory, WorkflowEditorFactory>();
        services.AddSingleton<IWorkflowLayoutDesignFactory, WorkflowLayoutDesignFactory>();
        services.AddSingleton<IWorkflowCatalog, WorkflowCatalog>();
        services.AddSingleton<IWorkflowEditorSession, WorkflowEditorSession>();
        services.AddSingleton<IWorkflowDragDropService, WorkflowDragDropService>();
        services.AddSingleton<IObservedWindowFilter, ObservedWindowFilter>();
        services.AddSingleton<WorkflowEditorInteractionViewModel>();
        services.AddSingleton<IWorkflowPresentationProjection, WorkflowPresentationProjection>();
        services.AddSingleton<IWorkflowRoleIdMapper, WorkflowRoleIdMapper>();
        services.AddSingleton<IMonitorTargetMapper, MonitorTargetMapper>();
        services.AddSingleton<IWorkflowSplitMonitorFactory, WorkflowSplitMonitorFactory>();
        services.AddSingleton<ISplitResizeStrategy, AdjacentPaneResizeStrategy>();
        services.AddSingleton<WorkflowWorkspaceViewModel>();
        services.AddSingleton<CommandPaletteViewModel>();
        services.AddSingleton<IExecutablePicker, ExecutablePicker>();
        services.AddSingleton<IExecutableLaunchTargetResolver, SquirrelExecutableLaunchTargetResolver>();
        services.AddSingleton<IProgramLauncher, WindowsProgramLauncher>();
        services.AddSingleton<ProgramWindowMatchStrategy>();
        services.AddSingleton<IStatefulWindowMatchStrategy, FileExplorerWindowMatchStrategy>();
        services.AddSingleton<IWindowMatchStrategy, CompositeWindowMatchStrategy>();
        services.AddSingleton<IMonitorResolutionStrategy, MonitorResolutionStrategy>();
        services.AddSingleton<IWorkspaceMonitorResolutionStrategy, WorkspaceMonitorResolutionStrategy>();
        services.AddSingleton<IWorkflowBoundsProjector, WeightedWorkflowBoundsProjector>();
        services.AddSingleton<ILayoutPresetProjector, LayoutPresetProjector>();
        services.AddSingleton<IWorkflowWindowResolver, PollingWorkflowWindowResolver>();
        services.AddSingleton<IWorkflowExecutionPlanner, WorkflowExecutionPlanner>();
        services.AddSingleton<IWorkflowExecutor, WorkflowExecutor>();
        services.AddSingleton<IWorkspaceWindowFocus, Win32WorkspaceWindowFocus>();
        services.AddSingleton<IWorkspaceWindowTransition, ExclusiveWorkspaceWindowTransition>();
        services.AddSingleton<IAdaptiveWindowGroupStrategy, GeometricAdaptiveWindowGroupStrategy>();
        services.AddSingleton<ISharedDividerResizeStrategy, SharedDividerResizeStrategy>();
        services.AddSingleton<IWindowLocationEventSource, WinEventWindowLocationEventSource>();
        services.AddSingleton<IWindowLocationUpdateScheduler, CoalescingWindowLocationUpdateScheduler>();
        services.AddSingleton<IWindowBatchPositioner, DeferWindowBatchPositioner>();
        services.AddSingleton<IAdaptiveLayoutTracker, AdaptiveLayoutTracker>();
        services.AddSingleton<IStartupRegistration, WindowsStartupRegistration>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<WorkflowExecutionViewModel>();
        services.AddSingleton<ShellStatusViewModel>();
        services.AddSingleton<SceneShellViewModel>();
        services.AddSingleton<IMainWindowConfigurator, MainWindowConfigurator>();
        services.AddSingleton<IWindowCursorPositioner, Win32WindowCursorPositioner>();
        services.AddSingleton<IShellShortcutMatcher, ShellShortcutMatcher>();
        services.AddSingleton<IShortcutRecorder, WindowsShortcutRecorder>();
        services.AddSingleton<WorkspaceSwitcherWindow>();
        services.AddSingleton<IWorkspaceSwitcher>(provider =>
            provider.GetRequiredService<WorkspaceSwitcherWindow>());
        services.AddSingleton<IScenaIconFactory, ScenaIconFactory>();
        services.AddSingleton<ITrayCommandMenu, Win32TrayCommandMenu>();
        services.AddSingleton<ITrayNotificationArea, Win32TrayNotificationArea>();
        services.AddSingleton<ITrayLifecycle, TrayLifecycle>();
        services.AddSingleton<MainWindow>();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }

    private static string GetWorkflowFilePath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Scena",
        "workflows.json");
}
