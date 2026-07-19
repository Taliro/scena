# Scena architecture

## Principles

Scena follows a feature-oriented architecture and a DDD business model.
Directories describe a concrete capability (`Workspaces`, `Interventions`,
`AdaptiveTracking`, `Tray`, and so on) instead of a generic technical layer.

The following rules are verified automatically:

- each class or type has one responsibility;
- variable behaviors are hidden behind contracts and strategies;
- concrete dependencies are injected at the composition root;
- no more than five top-level types live directly in one directory;
- no directory is named `Application`, `Domain`, or `Infrastructure`;
- business models depend on neither WinUI 3 nor Win32.

## Composition

```mermaid
flowchart LR
    App["App.xaml.cs"] --> Root["ScenaCompositionRoot"]
    Root --> UI["WinUI 3 Shell and Workspace"]
    Root --> Features["Tray, Settings, Palette, Interventions, and Updates"]
    Root --> Execution["WorkspaceExecution and AdaptiveTracking"]
    UI --> Workspaces["Scena.Workspaces"]
    Execution --> Layouts["Scena.Layouts"]
    Execution --> Control["Scena.AgentControl"]
    Features --> Control
    Control --> Pipe["JSONL named pipe v1"]
    Pipe --> Agent["Scena.Agent Rust"]
    Agent --> Win32["Win32 windows and monitors"]
```

`ScenaCompositionRoot` is the C# assembly point. It binds interfaces to
implementations and builds the main window. `bootstrap.rs` serves the same
purpose on the Rust side: the codec, command dispatcher, handlers, and Win32
adapters are composed there behind narrow ports.

The interface remains entirely in WinUI 3. Capabilities that WinUI 3 does not
provide—native notification-area integration, `RegisterHotKey`,
`SetWinEventHook`, and batch positioning—are isolated in C# or Rust Win32
adapters. They do not leak into the business model.

## Workspace model

`Workspace` is the persistent aggregate root. It owns a stable identity, a name,
and a collection of roles. Each `WorkspaceRole` combines:

- a `ProgramReference` with a launch target and executable path;
- optional Win32 class and title-fragment criteria;
- a logical monitor, order, orientation, and placement weight;
- optional intervention settings and a keyboard shortcut.

Program identities are unique per role. Two roles can therefore target two
different windows from the same executable. Matching favors precise criteria.
Only a program captured from an observed window may tolerate a stale title when
there is exactly one candidate. A criterion configured for a new instance
remains strict.

`JsonWorkspaceRepository` serializes a versioned document to
`%LOCALAPPDATA%\Scena\workspaces.json`. `AtomicFileWorkspaceDocumentStore`
replaces the file atomically to prevent partially written documents. The
interface creates, edits, and deletes these aggregates without a hard-coded
application list.

## Discovery and editing

The agent produces a snapshot of top-level monitors and windows with their
handles, bounds, processes, executable paths, classes, and titles. The
`Discovery` feature converts this snapshot into selectable windows.

`CompositeObservedProgramCapture` runs application-specific capture strategies
before falling back to the executable and Win32 identity. The File Explorer
strategy queries the Windows Shell window collection by HWND and stores the
active filesystem directory as a `ShellTarget`. When the original window no
longer exists, the resolver opens that directory and keeps matching strict so
that another Explorer window is not mistaken for the captured one. Other
application states require their own adapter, extension, or public API.

A program can be added in two ways:

1. select an already observed window to prefill its criteria;
2. select an executable `.exe` file directly.

The editor also supports drag and drop. `WorkspaceDragDropService` translates
drag data into editing actions: copying an observed window, moving a role before
an existing role, or moving it to the end of the workspace. Move buttons remain
available as a keyboard-accessible alternative.

The editor projects roles onto one linear split per monitor. Horizontal and
vertical orientations support N panes. Each pane size is a normalized relative
weight. A movable divider applies a resizing strategy to the two adjacent
panes; all other proportions remain consistent, and the stored value matches
the actual preview.

The current composition supports linear splits per monitor. Nested split trees
and free-form grids are outside the current scope.

## Automatic updates

The `Updates` feature is activated only for an Inno Setup installation. Its
coordinator composes independent release discovery, version policy, consent,
storage, verified download, and installer-launch services. At startup it reads
the latest non-draft, non-prerelease GitHub Release and compares its numeric tag
with the running assembly version.

No package is downloaded until the WinUI consent dialog is accepted. The setup
and its companion `.sha256` asset are then downloaded to a version-specific
directory under `%LOCALAPPDATA%\Scena\Updates`. A checksum mismatch prevents
execution. Once the elevated Inno Setup process starts, Scena follows its normal
shutdown path so global shortcuts and the owned Rust agent are released.

Network and release-metadata failures are isolated from application startup and
written to diagnostic logs. Development and portable builds are identified by
the absence of the Inno Setup uninstaller and therefore never update
themselves.

## Applying a workspace

```mermaid
sequenceDiagram
    participant UI as WorkspaceExecutionViewModel
    participant Resolver as PollingWorkspaceWindowResolver
    participant Planner as WorkspaceExecutionPlanner
    participant Client as Scena.AgentControl
    participant Agent as Rust agent
    participant Tracker as AdaptiveLayoutTracker

    UI->>Resolver: resolve persistent roles
    Resolver->>Agent: snapshot
    Resolver->>Resolver: launch and wait for missing programs
    UI->>Planner: project monitors, weights, and bounds
    Planner-->>UI: ordered targets
    UI->>Client: MoveWindowsAsync(targets)
    Client->>Agent: move_windows (one IPC frame)
    Agent->>Agent: BeginDeferWindowPos / DeferWindowPos
    Agent-->>UI: movements applied
    UI->>UI: hide previous handles and foreground the first target
    UI->>Tracker: track applied groups
```

Intervention roles are excluded from persistent workspace application. The
resolution strategy associates already open windows, launches missing
executables, and polls for them within a bounded waiting period. The monitor
strategy applies a deterministic fallback when the available topology differs
from the stored workspace.

The initial movement of all windows uses `move_windows`. One IPC frame carries
the batch, and the Rust agent uses deferred Win32 positioning to limit flicker
and intermediate states. `DwmGetWindowAttribute` supplies each window's
extended visible frame bounds; the movement layer expands the outer Win32
rectangle by the invisible resize insets so adjacent visible frames meet
exactly. Adaptive divider tracking uses the same visible-frame coordinate
system.

`ExclusiveWorkspaceWindowTransition` tracks the handles confirmed by the last
successful application. After the next workspace has been resolved, shown, and
positioned, handles that are no longer part of the active workspace are hidden.
Reapplying an earlier workspace shows its handles through `SWP_SHOWWINDOW`
before normal resolution, so hidden windows remain discoverable without a
launch-and-poll cycle. The previous set is hidden once the new placement has
succeeded. All workspace windows hidden by Scena are restored before the agent
shuts down.

New workspace placements persist the stable display device name rather than an
`HMONITOR` value. Native monitor handles from older files are accepted while
they remain valid. `WorkspaceMonitorResolutionStrategy` resolves stable targets
first, then maps stale targets to displays that are not already occupied by the
workspace. This prevents two formerly separate full-screen roles from being
merged into a split layout on the primary display after Windows reassigns a
monitor handle.

Explorer roles use a state-aware matcher. For each Explorer HWND, the matcher
queries the live Windows Shell directory and compares it with the captured
`ShellTarget`; it does not infer the folder from the mutable window title.
After the old workspace handles have been hidden, the desktop process raises
the first target in Z-order and requests foreground activation. Keeping this
operation in the interactive UI process avoids the foreground restrictions
that apply more often to the background agent.

## Diagnostics and activity trail

`QueuedLogFileWriter` owns one bounded channel and one background writer for
both log streams. Technical components depend on `IDiagnosticLogger`, while UI
entry points and catalog commands depend on `IActivityLogger`. This separation
keeps user intent readable without mixing it with handles, matching candidates,
and native operation results. Logs are stored below `%LOCALAPPDATA%\Scena\logs`
and retained for 14 days.

## Shared native resizing

After application, `AdaptiveLayoutTracker` rebuilds contiguous groups from the
targets that were actually moved. `WinEventWindowLocationEventSource` observes
`EVENT_OBJECT_LOCATIONCHANGE` only for tracked handles.

When a user resizes a tracked window:

1. `SharedDividerResizeStrategy` identifies the relevant shared divider;
2. it computes new neighbor bounds while preserving the group;
3. `DeferWindowBatchPositioner` applies the plan as one native batch;
4. the tracker ignores its own repositioning events to prevent a feedback
   loop.

This mechanism works on the real desktop after `Apply`, independently of the
WinUI 3 preview divider.

## Interventions and shortcuts

An intervention is a configurable temporary role, not a Teams-specific
integration. `Win32GlobalHotkeyRegistry` registers the selected shortcut for
each intervention in the active workspace. The registry continues to work when
the main window is hidden in the notification area.

On the first trigger, `InterventionController`:

- activates an already open matching window, or launches its program and waits
  for the window to appear;
- remembers the previously active handle;
- pushes the intervention onto a nestable stack.

A second shortcut trigger hides the window without closing it and restores the
previous focus. Selecting an intervention from the command palette is not a
toggle: it always displays and focuses the target without hiding an already
open intervention. During normal Scena shutdown, all still-hidden
interventions are restored on a best-effort basis so that no user application
is left invisible.

## Palette, settings, and lifecycle

The palette provides one shared index of workspaces, interventions, and
observed windows. It can be closed explicitly or by clicking its background.
Its execution path contains no inference or AI.

`SettingsViewModel` currently controls startup registration under
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Registry behavior is
encapsulated behind `IStartupRegistration`.

Closing the native window does not terminate Scena: `TrayLifecycle` hides it
and keeps the agent, hooks, and shortcuts alive. The native menu can reopen the
window or quit. Shutdown restores interventions, stops the IPC session,
terminates the tree of agent processes owned by this instance, and then closes
the UI. Orchestrated user processes are outside this tree and remain running.

## Agent and protocol

The local `scena.agent.v1` named pipe uses JSONL envelopes containing a protocol
name and version, request identifier, and typed payload. Every exchange has a
client-side timeout. The currently exposed commands are:

- `health`;
- `snapshot`;
- `activate_window`;
- `hide_window`;
- `move_window`;
- `move_windows`.

The agent enables Per-Monitor-V2 DPI awareness before opening the IPC server.
Window and work-area coordinates therefore remain consistent in multi-monitor
setups with different scale factors. Before movement, minimized or maximized
windows are restored without an unnecessary activation animation.

## Performance and determinism

- no AI in the critical path;
- global shortcuts resolved from in-memory tables;
- persistent Rust agent, with no restart for each command;
- reused IPC connection and timeout-bounded exchanges;
- one batch for initial workspace application;
- deferred Win32 batches for resize tracking;
- intervention windows hidden instead of relaunched;
- no mandatory functional animations;
- configuration interface separable from the resident engine.

## Validation

.NET tests are divided between the model and Desktop features. Rust tests cover
the codec, dispatch, commands, and adapters. Directory conventions are tested
against both C# and Rust sources.

The `tests/Scena.UiSmoke/Run-UiSmoke.ps1` harness complements these tests on an
interactive Windows desktop. It uses the actual unpackaged executable and
Windows UI Automation to validate the main visual paths and the close-to-tray /
quit lifecycle. It protects user state by backing up and restoring the
workspace file and Windows startup value.
