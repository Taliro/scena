# Scena UI smoke test

`Run-UiSmoke.ps1` drives the real unpackaged WinUI 3 executable through
Windows UI Automation. It checks the custom title/logo, primary commands,
settings, workflow creation and configuration, adaptive split resizing,
palette dismissal, real workflow application, shared desktop resizing,
configurable interventions, close-to-tray behavior, and the tray Quit
lifecycle.

The desktop portion applies an isolated workflow containing a uniquely titled
Command Prompt and PowerShell window. It verifies that Scena places them side
by side, drags their real shared boundary, and checks that the neighbouring
window adapts while the group's outside edge stays fixed. It then sends the
fixture's global `Ctrl+F24` shortcut, verifies that its Quick Notes intervention is
focused, sends the same shortcut again, and verifies both hiding and exact
focus restoration.

The harness is intentionally isolated:

- it refuses to start when a `Scena.Desktop` or `scena-agent` process already
  exists and never terminates those pre-existing processes;
- it backs up and restores `%LOCALAPPDATA%\Scena\workflows.json` byte-for-byte;
- it backs up and restores the `Scena` value under
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`;
- emergency cleanup targets only the desktop PID launched by the test and its
  owned `scena-agent` child PID;
- it records the pre-existing application and console-host PIDs, gives each
  fixture window a per-run title, closes only those unique windows, and never
  terminates a pre-existing host process;
- its temporary launch wrappers are removed after the run, including failure
  paths, and fixture processes are also recognized by their temporary command
  line.

Build the x64 Debug desktop first, then run from an interactive Windows desktop:

```powershell
dotnet build src\Scena.Desktop\Scena.Desktop.csproj --configuration Debug --no-restore -p:Platform=x64
powershell -NoProfile -ExecutionPolicy Bypass -File tests\Scena.UiSmoke\Run-UiSmoke.ps1
```

An explicit executable can be supplied with `-ExecutablePath`. The tray test
first performs a real pointer click on Scena's notification icon, then clicks
`Quitter Scena` through UI Automation. It falls back to the notification
callback and keyboard selection when the shell does not expose the icon or its
native menu. Because Windows can deny foreground activation to native popup
menus in automated, remote or locked sessions, `-SkipTrayQuit` is available;
the rest of the suite still runs, and cleanup stops only this test run.

Do not use this test in a non-interactive CI session: Windows UI Automation and
native pointer input require an unlocked interactive desktop.
