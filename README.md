# Scena

Scena is a window orchestrator for Windows. Users compose their own workspaces,
assign programs to roles, choose their monitor and placement, and restore the
entire setup with one command. The interface is built with WinUI 3, while
low-latency Win32 operations are delegated to a Rust agent.

## Available features

- workspace creation, editing, selection, and deletion;
- adding a program from a currently observed window or from a user-selected
  `.exe` file;
- dragging an observed window into a workspace and directly reordering
  applications that have already been added;
- identifying a window by executable, Win32 class, and title fragment,
  including when several windows use the same program;
- application-specific state capture strategies: File Explorer workspaces store
  and reopen the captured filesystem directory instead of opening Explorer Home;
- versioned JSON persistence with atomic writes to
  `%LOCALAPPDATA%\Scena\workspaces.json`;
- per-monitor horizontal or vertical layouts with any number of panes and a
  configurable relative size for each role;
- resizing adjacent panes with a divider in the editor;
- applying a workspace through a single batch IPC command, including launching
  and waiting for missing programs;
- edge-to-edge split placement that compensates for invisible DWM resize
  borders instead of leaving visual gaps between adjacent applications;
- exclusive workspace transitions: applying another workspace hides the
  windows from the previously applied one and restores the new workspace from
  its cached native handles before running normal matching;
- stable display persistence through Windows device names, with contextual
  remapping of legacy identifiers to an otherwise unoccupied display;
- native tracking of the applied layout: moving a divider between two windows
  adjusts neighboring windows as a shared group;
- temporary interventions for any program, with a customizable global
  shortcut, return stack, instant hiding, and restoration of the previous
  focus;
- a unified palette (`Ctrl+Space`) for searching workspaces, interventions,
  and windows;
- closing the palette by clicking its background;
- functional settings, including starting with Windows;
- closing the main window to the notification area;
- native `Open Scena` and `Quit Scena` commands from the notification area;
- an interface localized in English, French, and Simplified Chinese, selected
  automatically from the Windows display language;
- startup update checks against the latest stable GitHub Release, with explicit
  user consent before any download or installation and SHA-256 setup
  verification;
- shutdown of every owned Rust process when the application exits.

`Quit Scena` first restores hidden interventions, then stops the interface and
its Rust agents. User applications launched or arranged by a workspace are
never terminated by Scena.

## Diagnostic logs

Scena writes asynchronous, date-based logs to `%LOCALAPPDATA%\Scena\logs`:

- `diagnostic-yyyy-MM-dd.log` records technical window resolution, launch,
  placement, visibility, and foreground operations;
- `activity-yyyy-MM-dd.log` records high-level actions such as starting Scena,
  applying or editing a workspace, and selecting a palette result.

Activity logging never records keystrokes, search text, messages, or document
contents. Diagnostic entries may include executable paths, captured Explorer
directories, and window titles because those values are required to reproduce
matching failures. Files older than 14 days are removed automatically. The
bounded background writer keeps disk I/O out of shortcut and mouse event paths.

## Languages

Scena uses French for `fr-*` cultures, Simplified Chinese for `zh-Hans`,
`zh-CN`, `zh-SG`, and `zh-MY`, and English in every other case. The language is
selected from the Windows display language when the application starts.

## Technology stack

- **WinUI 3 / .NET 10**: interface, editing, composition, and settings;
- **C# + Win32**: notification area, global shortcuts, movement hooks, and
  native divider tracking;
- **Rust + Win32**: window and monitor inventory, activation, hiding, and
  movement;
- **JSONL named pipe v1**: local communication between the interface and the
  agent;
- **Microsoft.Extensions.DependencyInjection**: component composition.

WinUI 3 therefore provides the entire interface, but it is not sufficient on
its own for the notification area, system-wide shortcuts, and window hooks.
These integrations use Win32 behind injected contracts. This keeps the UI
modern without assigning responsibilities to WinUI 3 that it does not expose
natively.

## Requirements

- Windows 10 version 2004 or later;
- .NET 10 SDK;
- Rust 1.85 or later;
- Windows SDK 10.0.26100;
- x64 MSVC toolchain.

## Build and run

```powershell
dotnet restore Scena.slnx --configfile NuGet.Config --runtime win-x64
dotnet build Scena.slnx --configuration Debug --no-restore -p:Platform=x64
src\Scena.Desktop\bin\x64\Debug\net10.0-windows10.0.26100.0\win-x64\Scena.exe
```

Building `Scena.Desktop` also builds `Scena.Agent` with Cargo and copies
`scena-agent.exe` next to the WinUI 3 executable. Deployment is unpackaged and
self-contained for Windows App SDK.

## Build the installer

The Windows installer is produced with Inno Setup 6.3 or 7. It publishes a
self-contained x64 build of Scena, bundles the Rust agent, creates Start menu
and uninstall entries, and optionally creates a desktop shortcut.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-installer.ps1 -Version 0.1.0
```

The result is written to
`artifacts\installer\Scena-Setup-0.1.0-win-x64.exe`. Set `ISCC_PATH` if the
Inno Setup compiler is not installed in its standard directory. Add
`-PublishOnly` to generate only the publishable directory.

An update or uninstall stops `Scena.exe` and its agent before replacing files.
Uninstallation removes the
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run\Scena` value as well as
Scena shortcuts from both the user and common Startup directories. Workspaces
stored under `%LOCALAPPDATA%\Scena` are preserved.

### GitHub publishing

The `.github/workflows/release.yml` workflow runs only when a tag is pushed.
Accepted tags follow the `v1.2.3` or `1.2.3` format:

```powershell
git tag v0.1.0
git push origin v0.1.0
```

The action builds and tests Scena on Windows, creates the GitHub Release when
needed, and uploads the x64 setup together with its SHA-256 file.

Installed copies query GitHub's latest stable release endpoint at startup.
Portable and development builds skip this check. When a newer numeric version
is available, Scena asks the user whether to update. Choosing `Later` performs
no download. Choosing `Update now` downloads both release assets to
`%LOCALAPPDATA%\Scena\Updates`, verifies the setup SHA-256, starts Inno Setup,
and then performs Scena's normal clean shutdown.

## Automated checks

```powershell
dotnet test Scena.slnx --configuration Debug --no-restore -p:Platform=x64
dotnet format Scena.slnx --verify-no-changes --no-restore

Push-Location src\Scena.Agent
cargo fmt --check
cargo clippy --locked --all-targets -- -D warnings
cargo test --locked
Pop-Location
```

The .NET tests cover aggregates, persistence, layout strategies, the IPC
protocol, workspace execution, interventions, and adaptive tracking. They also
verify structural conventions: no more than five top-level types per directory
and no generic `Application`, `Domain`, or `Infrastructure` directories.

## Full UI smoke test

The smoke test controls the actual WinUI 3 executable through Windows UI
Automation. It requires an interactive, unlocked Windows session.

```powershell
dotnet build src\Scena.Desktop\Scena.Desktop.csproj --configuration Debug --no-restore -p:Platform=x64
powershell -NoProfile -ExecutionPolicy Bypass -File tests\Scena.UiSmoke\Run-UiSmoke.ps1
```

The script checks the logo and native window, settings, workspace editor,
adaptive divider, executable selection, palette, close-to-tray behavior, and
owned-agent shutdown. It backs up and restores the user's JSON file and Windows
startup value. It refuses to run when Scena or one of its agents is already
running.

An explicit path can be supplied with
`-ExecutablePath <path-to-Scena.exe>`. The `-SkipTrayQuit` option is reserved
for remote sessions that cannot automate the native notification-area menu.

## Modules

| Module | Responsibility |
|---|---|
| `Scena.Workspaces` | Workspace aggregate, programs, matching criteria, placements, interventions, and JSON persistence |
| `Scena.Layouts` | Normalized geometry and proportional split strategies |
| `Scena.Scenes` | Reusable role identifiers and primitives used by the layout engine |
| `Scena.Agent` | Win32 adapters and native Rust IPC server |
| `Scena.AgentControl` | Typed IPC client, session, and agent-process supervision |
| `Scena.Desktop` | WinUI 3 interface and user-facing features assembled by the composition root |
| `Scena.Core.Tests` | Business behavior, IPC, and structural convention tests |
| `Scena.Desktop.Tests` | Desktop feature tests that do not open the interface |
| `Scena.UiSmoke` | End-to-end validation on an interactive Windows desktop |

Architecture decisions and execution flows are detailed in
[`docs/architecture.md`](docs/architecture.md).


## Roadmap
- [ ] Add shortcut for move windows between Screen -> when move left or right, modal commng like action above.
- [ ] Add shortcut for move windows between layout (one shortcut, modal comming and ask user to choose move windows. They can use arrow to move)
