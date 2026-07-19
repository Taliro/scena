[CmdletBinding()]
param(
    [string]$ExecutablePath,
    [ValidateRange(5, 120)]
    [int]$TimeoutSeconds = 25,
    [switch]$SkipTrayQuit,
    [switch]$AllowExistingAgent
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Threading;

public static class ScenaUiSmokeNative
{
    private const uint InputMouse = 0;
    private const uint InputKeyboard = 1;
    private const uint MouseLeftDown = 0x0002;
    private const uint MouseLeftUp = 0x0004;
    private const uint MouseRightDown = 0x0008;
    private const uint MouseRightUp = 0x0010;
    private const uint KeyUp = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Value;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyboardInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X;
        public int Y;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NotifyIconIdentifier
    {
        public uint Size;
        public IntPtr WindowHandle;
        public uint Identifier;
        public Guid ItemGuid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool PostMessage(IntPtr window, uint message, IntPtr wordParameter, IntPtr longParameter);

    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wordParameter, IntPtr longParameter);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ScreenToClient(IntPtr window, ref NativePoint point);

    [DllImport("shell32.dll", PreserveSig = true)]
    private static extern int Shell_NotifyIconGetRect(
        ref NotifyIconIdentifier identifier,
        out NativeRect iconRectangle);

    public static bool Click(int x, int y)
    {
        if (!SetCursorPos(x, y))
        {
            return false;
        }

        Input[] inputs =
        {
            Mouse(MouseLeftDown),
            Mouse(MouseLeftUp),
        };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Input))) == inputs.Length;
    }

    public static bool ClickWindowAtScreenPoint(IntPtr window, int x, int y)
    {
        NativePoint point = new NativePoint();
        point.X = x;
        point.Y = y;
        if (!ScreenToClient(window, ref point))
        {
            return false;
        }

        int packedPoint = (point.Y << 16) | (point.X & 0xFFFF);
        bool down = PostMessage(window, 0x0201, new IntPtr(1), new IntPtr(packedPoint));
        bool up = PostMessage(window, 0x0202, IntPtr.Zero, new IntPtr(packedPoint));
        return down && up;
    }

    public static bool MoveCursor(int x, int y)
    {
        return SetCursorPos(x, y);
    }

    public static bool RightClickTrayIcon(IntPtr windowHandle, uint identifier)
    {
        NotifyIconIdentifier icon = new NotifyIconIdentifier();
        icon.Size = (uint)Marshal.SizeOf(typeof(NotifyIconIdentifier));
        icon.WindowHandle = windowHandle;
        icon.Identifier = identifier;
        NativeRect rectangle;
        if (Shell_NotifyIconGetRect(ref icon, out rectangle) != 0)
        {
            return false;
        }

        int x = rectangle.Left + ((rectangle.Right - rectangle.Left) / 2);
        int y = rectangle.Top + ((rectangle.Bottom - rectangle.Top) / 2);
        if (!SetCursorPos(x, y))
        {
            return false;
        }

        Input[] inputs =
        {
            Mouse(MouseRightDown),
            Mouse(MouseRightUp),
        };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Input))) == inputs.Length;
    }

    public static bool Drag(int startX, int startY, int endX, int endY)
    {
        if (!SetCursorPos(startX, startY) || !SendMouse(MouseLeftDown))
        {
            return false;
        }

        const int steps = 8;
        for (int step = 1; step <= steps; step++)
        {
            int x = startX + ((endX - startX) * step / steps);
            int y = startY + ((endY - startY) * step / steps);
            SetCursorPos(x, y);
            Thread.Sleep(20);
        }

        return SendMouse(MouseLeftUp);
    }

    public static bool PressKey(ushort virtualKey)
    {
        Input[] inputs =
        {
            Key(virtualKey, 0),
            Key(virtualKey, KeyUp),
        };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Input))) == inputs.Length;
    }

    public static bool PressChord(ushort modifierKey, ushort virtualKey)
    {
        Input[] inputs =
        {
            Key(modifierKey, 0),
            Key(virtualKey, 0),
            Key(virtualKey, KeyUp),
            Key(modifierKey, KeyUp),
        };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf(typeof(Input))) == inputs.Length;
    }

    private static bool SendMouse(uint flags)
    {
        Input[] inputs = { Mouse(flags) };
        return SendInput(1, inputs, Marshal.SizeOf(typeof(Input))) == 1;
    }

    private static Input Mouse(uint flags)
    {
        Input input = new Input();
        input.Type = InputMouse;
        input.Value.Mouse.Flags = flags;
        return input;
    }

    private static Input Key(ushort virtualKey, uint flags)
    {
        Input input = new Input();
        input.Type = InputKeyboard;
        input.Value.Keyboard.VirtualKey = virtualKey;
        input.Value.Keyboard.Flags = flags;
        return input;
    }
}
'@

$script:ProjectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$script:WorkspacePath = Join-Path $env:LOCALAPPDATA 'Scena\workspaces.json'
$script:WorkspaceDirectory = Split-Path -Parent $script:WorkspacePath
$script:RegistryPath = 'Software\Microsoft\Windows\CurrentVersion\Run'
$script:RegistryValueName = 'Scena'
$script:DesktopProcess = $null
$script:OwnedAgentIds = @()
$script:PreexistingAuxiliaryProcessIds = @()
$script:OwnedAuxiliaryProcessIds = @()
$script:OwnedAuxiliaryWindowHandles = @()
$script:AuxiliaryProcessNames = @('cmd', 'powershell', 'notepad', 'conhost', 'OpenConsole', 'WindowsTerminal')
$script:ConsoleHostProcessNames = @('conhost', 'OpenConsole', 'WindowsTerminal')
$script:WorkspaceBackupPath = $null
$script:WorkspaceExisted = $false
$script:WorkspaceDirectoryExisted = $false
$script:FixtureDirectory = $null
$script:FixtureToken = $null
$script:EditorWindowTitle = $null
$script:TerminalWindowTitle = $null
$script:NoteTitleToken = $null
$script:DragSourceWindowTitle = $null
$script:DragSourceLauncher = $null
$script:RunValueBackup = $null
$script:UserStateBackedUp = $false
$script:Failures = 0
$script:Passed = 0

function Write-Pass {
    param([Parameter(Mandatory)][string]$Message)
    $script:Passed++
    Write-Host "[PASS] $Message" -ForegroundColor Green
}

function Write-Skip {
    param([Parameter(Mandatory)][string]$Message)
    Write-Host "[SKIP] $Message" -ForegroundColor Yellow
}

function Assert-Scena {
    param(
        [Parameter(Mandatory)][bool]$Condition,
        [Parameter(Mandatory)][string]$Message
    )

    if (-not $Condition) {
        throw "Assertion failed: $Message"
    }

    Write-Pass $Message
}

function Wait-ForObject {
    param(
        [Parameter(Mandatory)][scriptblock]$Probe,
        [int]$TimeoutMilliseconds = ($TimeoutSeconds * 1000),
        [int]$PollMilliseconds = 100
    )

    $deadline = [DateTime]::UtcNow.AddMilliseconds($TimeoutMilliseconds)
    do {
        try {
            $value = & $Probe
            if ($null -ne $value -and $value -ne $false) {
                return $value
            }
        }
        catch {
            # UI Automation elements can become stale while WinUI rebuilds a subtree.
        }

        Start-Sleep -Milliseconds $PollMilliseconds
    }
    while ([DateTime]::UtcNow -lt $deadline)

    return $null
}

function Test-UiaVisible {
    param([object]$Element)

    if ($null -eq $Element) {
        return $false
    }

    try {
        return -not $Element.Current.IsOffscreen
    }
    catch {
        return $false
    }
}

function Find-UiaByName {
    param(
        [Parameter(Mandatory)][object]$Root,
        [Parameter(Mandatory)][string]$Name,
        [object]$ControlType = $null,
        [bool]$VisibleOnly = $true
    )

    $nameCondition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::NameProperty,
        $Name)
    $condition = $nameCondition
    if ($null -ne $ControlType) {
        $typeCondition = [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            $ControlType)
        $condition = [System.Windows.Automation.AndCondition]::new($nameCondition, $typeCondition)
    }

    $elements = $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
    foreach ($element in $elements) {
        if (-not $VisibleOnly -or (Test-UiaVisible $element)) {
            return $element
        }
    }

    return $null
}

function Find-UiaByAutomationId {
    param(
        [Parameter(Mandatory)][object]$Root,
        [Parameter(Mandatory)][string]$AutomationId,
        [bool]$VisibleOnly = $true
    )

    $condition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::AutomationIdProperty,
        $AutomationId)
    $elements = $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
    foreach ($element in $elements) {
        if (-not $VisibleOnly -or (Test-UiaVisible $element)) {
            return $element
        }
    }

    return $null
}

function Get-UiaCountByName {
    param(
        [Parameter(Mandatory)][object]$Root,
        [Parameter(Mandatory)][string]$Name
    )

    $condition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::NameProperty,
        $Name)
    return $Root.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        $condition).Count
}

function Get-UiaCountByNamePrefix {
    param(
        [Parameter(Mandatory)][object]$Root,
        [Parameter(Mandatory)][string]$Prefix
    )

    $elements = $Root.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition)
    $count = 0
    foreach ($element in $elements) {
        try {
            if ($element.Current.Name.StartsWith($Prefix, [StringComparison]::Ordinal)) {
                $count++
            }
        }
        catch {
            # Ignore elements that disappear while the WinUI tree is rebuilt.
        }
    }

    return $count
}

function Find-MainWindow {
    param([Parameter(Mandatory)][int]$ProcessId)

    $condition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::ProcessIdProperty,
        $ProcessId)
    $windows = [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
        [System.Windows.Automation.TreeScope]::Children,
        $condition)
    foreach ($window in $windows) {
        try {
            if ($window.Current.Name -eq 'Scena' -and -not $window.Current.IsOffscreen) {
                return $window
            }
        }
        catch {
            # Continue until the stable top-level window is available.
        }
    }

    return $null
}

function Find-TopLevelWindowByTitleContains {
    param([Parameter(Mandatory)][string]$TitleFragment)

    $windows = [System.Windows.Automation.AutomationElement]::RootElement.FindAll(
        [System.Windows.Automation.TreeScope]::Children,
        [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($window in $windows) {
        try {
            if (-not $window.Current.IsOffscreen -and
                $window.Current.Name.IndexOf(
                    $TitleFragment,
                    [StringComparison]::OrdinalIgnoreCase) -ge 0) {
                return $window
            }
        }
        catch {
            # A top-level window can disappear while the desktop tree is enumerated.
        }
    }

    return $null
}

function Get-TestWindowState {
    param([Parameter(Mandatory)][string]$TitleFragment)

    $window = Find-TopLevelWindowByTitleContains -TitleFragment $TitleFragment
    if ($null -eq $window) {
        return $null
    }

    try {
        return [pscustomobject]@{
            Element = $window
            Handle = [IntPtr]$window.Current.NativeWindowHandle
            ProcessId = [int]$window.Current.ProcessId
            Rectangle = $window.Current.BoundingRectangle
        }
    }
    catch {
        return $null
    }
}

function Register-TestAuxiliaryWindow {
    param(
        [Parameter(Mandatory)][object]$WindowState,
        [Parameter(Mandatory)][string]$ExpectedProcessName
    )

    $process = Get-Process -Id $WindowState.ProcessId -ErrorAction Stop
    Assert-Scena (
        $process.ProcessName.Equals($ExpectedProcessName, [StringComparison]::OrdinalIgnoreCase) -or
        $script:ConsoleHostProcessNames -contains $process.ProcessName) `
        "The '$ExpectedProcessName' fixture is represented by its app or an isolated console host"
    Assert-Scena ($WindowState.Handle -ne [IntPtr]::Zero) `
        "The '$ExpectedProcessName' fixture exposes a closeable native window"
    $script:OwnedAuxiliaryWindowHandles = @(
        $script:OwnedAuxiliaryWindowHandles + $WindowState.Handle | Sort-Object -Unique)
    if ($script:PreexistingAuxiliaryProcessIds -notcontains $process.Id) {
        $script:OwnedAuxiliaryProcessIds = @(
            $script:OwnedAuxiliaryProcessIds + $process.Id | Sort-Object -Unique)
    }
}

function Test-HorizontalAdjacency {
    param(
        [Parameter(Mandatory)][object]$LeftRectangle,
        [Parameter(Mandatory)][object]$RightRectangle,
        [double]$Tolerance = 24
    )

    return $LeftRectangle.Width -gt 200 -and
        $RightRectangle.Width -gt 200 -and
        [Math]::Abs($LeftRectangle.Top - $RightRectangle.Top) -le $Tolerance -and
        [Math]::Abs($LeftRectangle.Bottom - $RightRectangle.Bottom) -le $Tolerance -and
        [Math]::Abs($LeftRectangle.Right - $RightRectangle.Left) -le $Tolerance
}

function Invoke-Uia {
    param([Parameter(Mandatory)][object]$Element)

    $pattern = $null
    if ($Element.TryGetCurrentPattern(
            [System.Windows.Automation.InvokePattern]::Pattern,
            [ref]$pattern)) {
        ([System.Windows.Automation.InvokePattern]$pattern).Invoke()
        return
    }

    if ($Element.TryGetCurrentPattern(
            [System.Windows.Automation.TogglePattern]::Pattern,
            [ref]$pattern)) {
        ([System.Windows.Automation.TogglePattern]$pattern).Toggle()
        return
    }

    if ($Element.TryGetCurrentPattern(
            [System.Windows.Automation.SelectionItemPattern]::Pattern,
            [ref]$pattern)) {
        ([System.Windows.Automation.SelectionItemPattern]$pattern).Select()
        return
    }

    throw "The UI element '$($Element.Current.Name)' does not expose an invokable UI Automation pattern."
}

function Get-RunValueBackup {
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($script:RegistryPath, $false)
    if ($null -eq $key) {
        return [pscustomobject]@{ Exists = $false; Value = $null; Kind = $null }
    }

    try {
        if (-not ($key.GetValueNames() -contains $script:RegistryValueName)) {
            return [pscustomobject]@{ Exists = $false; Value = $null; Kind = $null }
        }

        return [pscustomobject]@{
            Exists = $true
            Value = $key.GetValue(
                $script:RegistryValueName,
                $null,
                [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
            Kind = $key.GetValueKind($script:RegistryValueName)
        }
    }
    finally {
        $key.Dispose()
    }
}

function Restore-RunValue {
    param([Parameter(Mandatory)][object]$Backup)

    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($script:RegistryPath, $true)
    try {
        if ($Backup.Exists) {
            $key.SetValue($script:RegistryValueName, $Backup.Value, $Backup.Kind)
        }
        else {
            $key.DeleteValue($script:RegistryValueName, $false)
        }
    }
    finally {
        $key.Dispose()
    }
}

function Backup-UserState {
    $script:WorkspaceDirectoryExisted = Test-Path -LiteralPath $script:WorkspaceDirectory -PathType Container
    $script:WorkspaceExisted = Test-Path -LiteralPath $script:WorkspacePath -PathType Leaf
    $backupDirectory = Join-Path ([IO.Path]::GetTempPath()) ('Scena.UiSmoke.' + [Guid]::NewGuid().ToString('N'))
    [IO.Directory]::CreateDirectory($backupDirectory) | Out-Null
    $script:WorkspaceBackupPath = Join-Path $backupDirectory 'workspaces.json'
    if ($script:WorkspaceExisted) {
        [IO.File]::Copy($script:WorkspacePath, $script:WorkspaceBackupPath, $true)
    }

    $script:RunValueBackup = Get-RunValueBackup
    $script:UserStateBackedUp = $true
}

function Restore-UserState {
    if (-not $script:UserStateBackedUp) {
        return
    }

    if ($null -ne $script:RunValueBackup) {
        Restore-RunValue $script:RunValueBackup
    }

    if ($script:WorkspaceExisted) {
        [IO.Directory]::CreateDirectory($script:WorkspaceDirectory) | Out-Null
        [IO.File]::Copy($script:WorkspaceBackupPath, $script:WorkspacePath, $true)
    }
    elseif (Test-Path -LiteralPath $script:WorkspacePath -PathType Leaf) {
        Remove-Item -LiteralPath $script:WorkspacePath -Force
    }

    if (-not $script:WorkspaceDirectoryExisted -and
        (Test-Path -LiteralPath $script:WorkspaceDirectory -PathType Container) -and
        -not (Get-ChildItem -LiteralPath $script:WorkspaceDirectory -Force | Select-Object -First 1)) {
        Remove-Item -LiteralPath $script:WorkspaceDirectory -Force
    }

    if ($null -ne $script:WorkspaceBackupPath) {
        $backupDirectory = Split-Path -Parent $script:WorkspaceBackupPath
        if (Test-Path -LiteralPath $backupDirectory -PathType Container) {
            Remove-Item -LiteralPath $backupDirectory -Recurse -Force
        }
    }

    if ($null -ne $script:FixtureDirectory -and
        (Test-Path -LiteralPath $script:FixtureDirectory -PathType Container)) {
        Remove-Item -LiteralPath $script:FixtureDirectory -Recurse -Force
    }
}

function Write-SmokeWorkspaceFixture {
    [IO.Directory]::CreateDirectory($script:WorkspaceDirectory) | Out-Null
    $system32 = Join-Path $env:SystemRoot 'System32'
    $powerShell = Join-Path $system32 'WindowsPowerShell\v1.0\powershell.exe'
    $commandPrompt = Join-Path $system32 'cmd.exe'
    $script:FixtureDirectory = Join-Path (
        [IO.Path]::GetTempPath()) ('Scena.UiSmoke.Fixture.' + [Guid]::NewGuid().ToString('N'))
    [IO.Directory]::CreateDirectory($script:FixtureDirectory) | Out-Null
    $script:FixtureToken = 'scena-ui-smoke-' + [Guid]::NewGuid().ToString('N')
    $script:EditorWindowTitle = $script:FixtureToken + '-editor'
    $script:TerminalWindowTitle = $script:FixtureToken + '-terminal'
    $script:NoteTitleToken = $script:FixtureToken + '-note'
    $script:DragSourceWindowTitle = $script:FixtureToken + '-drag-source'

    $editorLauncher = Join-Path $script:FixtureDirectory 'launch-editor.cmd'
    $terminalLauncher = Join-Path $script:FixtureDirectory 'launch-terminal.cmd'
    $notesLauncher = Join-Path $script:FixtureDirectory 'launch-notes.cmd'
    $script:DragSourceLauncher = Join-Path $script:FixtureDirectory 'launch-drag-source.cmd'
    $utf8 = New-Object System.Text.UTF8Encoding -ArgumentList $false

    $editorLauncherContent = @"
@echo off
title $($script:EditorWindowTitle)
echo Scena UI smoke fixture. This window is closed automatically by the test.
pause >nul
"@
    $terminalLauncherContent = @"
@echo off
start "$($script:TerminalWindowTitle)" "$powerShell" -NoLogo -NoProfile -NoExit -Command "`$Host.UI.RawUI.WindowTitle='$($script:TerminalWindowTitle)'; while (`$true) { Start-Sleep -Seconds 3600 }"
"@
    $notesLauncherContent = @"
@echo off
title $($script:NoteTitleToken)
echo Scena UI smoke intervention fixture. This window is closed automatically by the test.
pause ^>nul
"@
    $dragSourceLauncherContent = @"
@echo off
title $($script:DragSourceWindowTitle)
echo Scena UI drag source. This window is closed automatically by the test.
pause ^>nul
"@
    [IO.File]::WriteAllText($editorLauncher, $editorLauncherContent, $utf8)
    [IO.File]::WriteAllText($terminalLauncher, $terminalLauncherContent, $utf8)
    [IO.File]::WriteAllText($notesLauncher, $notesLauncherContent, $utf8)
    [IO.File]::WriteAllText($script:DragSourceLauncher, $dragSourceLauncherContent, $utf8)

    $document = [ordered]@{
        schemaVersion = 1
        workspaces = @(
            [ordered]@{
                id = '8b353a30-80f1-41b7-ae0f-7ad60060803f'
                name = 'UI Smoke Workspace'
                roles = @(
                    [ordered]@{
                        id = '735bf5bd-c9c0-4c96-a735-ab34e30fd5b1'
                        name = 'Quick Notes'
                        program = [ordered]@{
                            id = 'ui-smoke-notepad'
                            displayName = 'Quick Notes'
                            launchTarget = $notesLauncher
                            origin = 'installed'
                            launchKind = 'executable'
                            executablePath = $commandPrompt
                            windowMatch = [ordered]@{
                                windowClass = $null
                                titleContains = $script:NoteTitleToken
                            }
                        }
                        placement = [ordered]@{
                            monitor = 'primary'
                            slot = 'main'
                            order = 0
                            orientation = 'horizontal'
                            weight = 1.0
                        }
                        intervention = [ordered]@{
                            modifiers = 'control'
                            key = 'F24'
                        }
                    },
                    [ordered]@{
                        id = 'ac54f073-0f23-4bdb-8248-dd5ef35646b0'
                        name = 'Editor'
                        program = [ordered]@{
                            id = 'ui-smoke-cmd'
                            displayName = 'Command Prompt'
                            launchTarget = $editorLauncher
                            origin = 'installed'
                            launchKind = 'executable'
                            executablePath = (Join-Path $system32 'cmd.exe')
                            windowMatch = [ordered]@{
                                windowClass = $null
                                titleContains = $script:EditorWindowTitle
                            }
                        }
                        placement = [ordered]@{
                            monitor = 'primary'
                            slot = 'main'
                            order = 1
                            orientation = 'horizontal'
                            weight = 1.0
                        }
                        intervention = $null
                    },
                    [ordered]@{
                        id = '874c27fc-b71a-4ea2-8c2e-255d80c3aaab'
                        name = 'Terminal'
                        program = [ordered]@{
                            id = 'ui-smoke-powershell'
                            displayName = 'PowerShell'
                            launchTarget = $terminalLauncher
                            origin = 'installed'
                            launchKind = 'executable'
                            executablePath = $powerShell
                            windowMatch = [ordered]@{
                                windowClass = $null
                                titleContains = $script:TerminalWindowTitle
                            }
                        }
                        placement = [ordered]@{
                            monitor = 'primary'
                            slot = 'main'
                            order = 2
                            orientation = 'horizontal'
                            weight = 1.0
                        }
                        intervention = $null
                    }
                )
            }
        )
    }

    $json = $document | ConvertTo-Json -Depth 12
    [IO.File]::WriteAllText($script:WorkspacePath, $json + [Environment]::NewLine, $utf8)
}

function Resolve-ScenaExecutable {
    if (-not [string]::IsNullOrWhiteSpace($ExecutablePath)) {
        return (Resolve-Path -LiteralPath $ExecutablePath).Path
    }

    $bin = Join-Path $script:ProjectRoot 'src\Scena.Desktop\bin'
    $candidate = Get-ChildItem -LiteralPath $bin -Filter 'Scena.exe' -File -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match '[\\/]Debug[\\/]' } |
        Sort-Object LastWriteTimeUtc -Descending |
        Select-Object -First 1
    if ($null -eq $candidate) {
        throw "Scena.exe was not found under '$bin'. Build the Debug desktop project first."
    }

    return $candidate.FullName
}

function Get-ScenaProcesses {
    return @(Get-Process -ErrorAction SilentlyContinue | Where-Object {
        $_.ProcessName -in @('Scena', 'scena-agent')
    })
}

function Stop-StaleUiSmokeFixtures {
    $fixtureProcesses = Get-CimInstance Win32_Process -ErrorAction SilentlyContinue | Where-Object {
        $_.Name -in @('cmd.exe', 'powershell.exe', 'notepad.exe') -and
        $null -ne $_.CommandLine -and
        ($_.CommandLine.IndexOf('Scena.UiSmoke.Fixture.', [StringComparison]::OrdinalIgnoreCase) -ge 0 -or
         $_.CommandLine.IndexOf('scena-ui-smoke-', [StringComparison]::OrdinalIgnoreCase) -ge 0)
    }
    foreach ($fixtureProcess in $fixtureProcesses) {
        Stop-Process -Id ([int]$fixtureProcess.ProcessId) -Force -ErrorAction SilentlyContinue
    }
}

function Update-OwnedAgentIds {
    if ($null -eq $script:DesktopProcess) {
        return
    }

    try {
        $children = Get-CimInstance Win32_Process -Filter "Name = 'scena-agent.exe'" -ErrorAction Stop |
            Where-Object { [int]$_.ParentProcessId -eq $script:DesktopProcess.Id } |
            Select-Object -ExpandProperty ProcessId
        $script:OwnedAgentIds = @($script:OwnedAgentIds + $children | Sort-Object -Unique)
    }
    catch {
        # Never broaden cleanup to every process with the same name. The desktop
        # process remains responsible for its child when parent lookup is denied.
        Write-Host "[WARN] Owned agent lookup failed: $($_.Exception.Message)" -ForegroundColor Yellow
    }
}

function Stop-TestProcesses {
    if ($null -ne $script:DesktopProcess) {
        try {
            $script:DesktopProcess.Refresh()
            if (-not $script:DesktopProcess.HasExited -and $script:DesktopProcess.ProcessName -eq 'Scena') {
                Stop-Process -Id $script:DesktopProcess.Id -Force -ErrorAction SilentlyContinue
                $script:DesktopProcess.WaitForExit(5000) | Out-Null
            }
        }
        catch {
            # The desktop process has already exited.
        }
    }

    Update-OwnedAgentIds
    foreach ($agentId in $script:OwnedAgentIds) {
        try {
            $agent = Get-Process -Id $agentId -ErrorAction Stop
            if ($agent.ProcessName -eq 'scena-agent') {
                Stop-Process -Id $agentId -Force -ErrorAction SilentlyContinue
            }
        }
        catch {
            # The owned agent has already exited.
        }
    }

    foreach ($windowHandle in @($script:OwnedAuxiliaryWindowHandles | Sort-Object -Unique)) {
        [ScenaUiSmokeNative]::PostMessage(
            [IntPtr]$windowHandle,
            0x0010,
            [IntPtr]::Zero,
            [IntPtr]::Zero) | Out-Null
    }

    foreach ($processId in @($script:OwnedAuxiliaryProcessIds | Sort-Object -Unique)) {
        if ($script:PreexistingAuxiliaryProcessIds -contains $processId) {
            continue
        }

        try {
            $process = Get-Process -Id $processId -ErrorAction Stop
            if ($script:AuxiliaryProcessNames -contains $process.ProcessName) {
                Stop-Process -Id $processId -Force -ErrorAction SilentlyContinue
            }
        }
        catch {
            # This test-owned helper has already exited.
        }
    }

    Stop-StaleUiSmokeFixtures
}

function Get-WindowIcon {
    param([Parameter(Mandatory)][IntPtr]$WindowHandle)

    $wmGetIcon = 0x007F
    foreach ($iconType in @(2, 0, 1)) {
        $icon = [ScenaUiSmokeNative]::SendMessage(
            $WindowHandle,
            $wmGetIcon,
            [IntPtr]$iconType,
            [IntPtr]::Zero)
        if ($icon -ne [IntPtr]::Zero) {
            return $icon
        }
    }

    return [IntPtr]::Zero
}

function Invoke-TrayQuit {
    param([Parameter(Mandatory)][IntPtr]$WindowHandle)

    $callbackMessage = 0x8053
    $rightButtonUp = 0x0205
    $openedWithRealPointer = [ScenaUiSmokeNative]::RightClickTrayIcon($WindowHandle, 1)
    if (-not $openedWithRealPointer) {
        [ScenaUiSmokeNative]::MoveCursor(160, 160) | Out-Null
        if (-not [ScenaUiSmokeNative]::PostMessage(
                $WindowHandle,
                $callbackMessage,
                [IntPtr]::Zero,
                [IntPtr]$rightButtonUp)) {
            throw 'Could not open the notification-area menu for Scena.'
        }
    }

    $quitName = 'Quitter Scena'
    $quitItem = Wait-ForObject -TimeoutMilliseconds 3000 -Probe {
        Find-UiaByName `
            -Root ([System.Windows.Automation.AutomationElement]::RootElement) `
            -Name $quitName `
            -ControlType ([System.Windows.Automation.ControlType]::MenuItem)
    }
    if ($null -ne $quitItem) {
        try {
            Invoke-Uia $quitItem
            return
        }
        catch {
            # Fall back to keyboard selection if the native menu closed while it was inspected.
        }
    }

    # Native popup menus are not exposed through UIA on every Windows build.
    # End selects the last item (Quitter Scena), then Enter confirms it.
    [ScenaUiSmokeNative]::PressKey(0x23) | Out-Null
    Start-Sleep -Milliseconds 80
    [ScenaUiSmokeNative]::PressKey(0x0D) | Out-Null
}

$exitCode = 1
try {
    Assert-Scena ([Environment]::UserInteractive) 'The test is running in an interactive Windows session'
    $existing = @(Get-ScenaProcesses)
    $blockingProcesses = @($existing | Where-Object {
        $_.ProcessName -eq 'Scena' -or -not $AllowExistingAgent
    })
    if ($blockingProcesses.Count -gt 0) {
        $details = ($blockingProcesses | ForEach-Object { "$($_.ProcessName)#$($_.Id)" }) -join ', '
        throw "Close the existing Scena processes before the smoke test. Found: $details. Nothing was terminated."
    }
    if ($existing.Count -gt 0) {
        Write-Skip 'A pre-existing Scena agent is preserved; child-agent lifecycle checks are limited for this run.'
    }

    Stop-StaleUiSmokeFixtures

    $script:PreexistingAuxiliaryProcessIds = @(
        Get-Process -ErrorAction SilentlyContinue |
            Where-Object { $script:AuxiliaryProcessNames -contains $_.ProcessName } |
            Select-Object -ExpandProperty Id)
    Write-Host (
        "[INFO] Recorded {0} pre-existing auxiliary process PID(s); none will be terminated." -f `
            $script:PreexistingAuxiliaryProcessIds.Count) -ForegroundColor Cyan

    $resolvedExecutable = Resolve-ScenaExecutable
    Assert-Scena (Test-Path -LiteralPath $resolvedExecutable -PathType Leaf) 'The unpackaged Scena executable exists'
    Backup-UserState
    Write-SmokeWorkspaceFixture
    Start-Process -FilePath $script:DragSourceLauncher -WorkingDirectory $script:FixtureDirectory | Out-Null
    $dragSourceWindow = Wait-ForObject -Probe {
        Get-TestWindowState -TitleFragment $script:DragSourceWindowTitle
    }
    Assert-Scena ($null -ne $dragSourceWindow) 'The drag-and-drop fixture window is available'
    Register-TestAuxiliaryWindow -WindowState $dragSourceWindow -ExpectedProcessName 'cmd'
    Write-Host "[INFO] Launching $resolvedExecutable" -ForegroundColor Cyan
    $script:DesktopProcess = Start-Process `
        -FilePath $resolvedExecutable `
        -WorkingDirectory (Split-Path -Parent $resolvedExecutable) `
        -PassThru

    $mainWindow = Wait-ForObject -Probe { Find-MainWindow -ProcessId $script:DesktopProcess.Id }
    Assert-Scena ($null -ne $mainWindow) 'The Scena main window became available through UI Automation'
    Assert-Scena ($mainWindow.Current.Name -eq 'Scena') 'The native window title is Scena'

    $script:DesktopProcess.Refresh()
    $windowHandle = $script:DesktopProcess.MainWindowHandle
    if ($windowHandle -eq [IntPtr]::Zero) {
        $windowHandle = [IntPtr]$mainWindow.Current.NativeWindowHandle
    }
    Assert-Scena ($windowHandle -ne [IntPtr]::Zero) 'The Scena window exposes a native handle'
    $icon = Wait-ForObject -TimeoutMilliseconds 5000 -Probe {
        $candidate = Get-WindowIcon -WindowHandle $windowHandle
        if ($candidate -ne [IntPtr]::Zero) { $candidate } else { $null }
    }
    Assert-Scena ($null -ne $icon) 'The Scena logo is installed as the native window icon'
    Assert-Scena ($null -ne (Find-UiaByName -Root $mainWindow -Name 'Scena')) 'The Scena brand title is visible in the custom title bar'

    $createName = 'Cr' + [char]0x00E9 + 'er un workspace'
    $settingsName = 'Param' + [char]0x00E8 + 'tres'
    $closeSettingsName = 'Fermer les param' + [char]0x00E8 + 'tres'
    $modifyName = 'Modifier le workspace'
    $paletteName = 'Ouvrir la palette'
    foreach ($buttonName in @($createName, $settingsName, $modifyName, $paletteName)) {
        $button = Find-UiaByName -Root $mainWindow -Name $buttonName -ControlType ([System.Windows.Automation.ControlType]::Button)
        Assert-Scena ($null -ne $button) "The '$buttonName' command is visible"
    }

    Assert-Scena ($null -ne (Find-UiaByName -Root $mainWindow -Name 'Editor')) 'The home page represents the non-empty real monitor layout'
    Assert-Scena ($null -ne (Find-UiaByName -Root $mainWindow -Name 'Quick Notes')) 'The home page represents interventions separately from monitor layouts'

    $settingsButton = Find-UiaByName -Root $mainWindow -Name $settingsName -ControlType ([System.Windows.Automation.ControlType]::Button)
    Invoke-Uia $settingsButton
    $startupName = 'D' + [char]0x00E9 + 'marrer avec Windows'
    $startupToggle = Wait-ForObject -Probe {
        Find-UiaByName -Root $mainWindow -Name $startupName -ControlType ([System.Windows.Automation.ControlType]::Button)
    }
    if ($null -eq $startupToggle) {
        $startupToggle = Wait-ForObject -Probe { Find-UiaByName -Root $mainWindow -Name $startupName }
    }
    Assert-Scena ($null -ne $startupToggle) 'Settings opens and exposes the Start with Windows preference'
    $closeSettings = Find-UiaByName -Root $mainWindow -Name $closeSettingsName -ControlType ([System.Windows.Automation.ControlType]::Button)
    Assert-Scena ($null -ne $closeSettings) 'Settings exposes a close command'
    Invoke-Uia $closeSettings
    $settingsClosed = Wait-ForObject -Probe {
        $candidate = Find-UiaByName -Root $mainWindow -Name $closeSettingsName -VisibleOnly $false
        if (-not (Test-UiaVisible $candidate)) { $true } else { $null }
    }
    Assert-Scena ([bool]$settingsClosed) 'Settings closes without leaving its modal visible'

    $modifyButton = Find-UiaByName -Root $mainWindow -Name $modifyName -ControlType ([System.Windows.Automation.ControlType]::Button)
    Invoke-Uia $modifyButton
    $editorTitle = Wait-ForObject -Probe {
        Find-UiaByName -Root $mainWindow -Name 'Ajouter une application' -ControlType ([System.Windows.Automation.ControlType]::Button)
    }
    if ($null -eq $editorTitle) {
        $textCondition = [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::Text)
        $visibleText = $mainWindow.FindAll([System.Windows.Automation.TreeScope]::Descendants, $textCondition) |
            Where-Object { Test-UiaVisible $_ } |
            ForEach-Object { $_.Current.Name } |
            Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
        Write-Host ('[DIAGNOSTIC] Visible UI text: ' + ($visibleText -join ' | ')) -ForegroundColor Yellow
    }
    Assert-Scena ($null -ne $editorTitle) 'The full-screen workspace editor opens'

    $customShortcutName = 'Raccourci personnalis' + [char]0x00E9
    $interventionName = 'Intervention ponctuelle'
    $editorPane = Wait-ForObject -Probe {
        Find-UiaByName -Root $mainWindow -Name 'Modifier Editor' -ControlType ([System.Windows.Automation.ControlType]::Button)
    }
    $terminalPane = Wait-ForObject -Probe {
        Find-UiaByName -Root $mainWindow -Name 'Modifier Terminal' -ControlType ([System.Windows.Automation.ControlType]::Button)
    }
    Assert-Scena ($null -ne $editorPane -and $null -ne $terminalPane) 'The monitor previews expose both workspace applications'
    Invoke-Uia $editorPane

    foreach ($controlName in @('Nom', ([char]0x00C9 + 'cran'), 'Grille en quatre', 'Taille relative dans les lignes ou colonnes', $interventionName, $customShortcutName, 'Enregistrer le workspace')) {
        $control = Wait-ForObject -Probe { Find-UiaByName -Root $mainWindow -Name $controlName -VisibleOnly $false }
        Assert-Scena ($null -ne $control) "Selecting an application exposes '$controlName' in the properties pane"
    }
    $roleButtonsBeforeAdd = Get-UiaCountByNamePrefix -Root $mainWindow -Prefix 'Modifier '

    $addApplication = Find-UiaByName -Root $mainWindow -Name 'Ajouter une application' -ControlType ([System.Windows.Automation.ControlType]::Button)
    Assert-Scena ($null -ne $addApplication) 'The workspace editor exposes the application picker command'
    Invoke-Uia $addApplication
    $searchHeader = Wait-ForObject -Probe { Find-UiaByName -Root $mainWindow -Name 'Rechercher' }
    Assert-Scena ($null -ne $searchHeader) 'The searchable application picker opens'
    $observedApplication = Wait-ForObject -Probe {
        $condition = [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::ListItem)
        $items = $mainWindow.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
        foreach ($item in $items) {
            if (Test-UiaVisible $item) { return $item }
        }

        return $null
    }
    Assert-Scena ($null -ne $observedApplication) 'The picker lists a currently open application'
    $buttonCondition = [System.Windows.Automation.PropertyCondition]::new(
        [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
        [System.Windows.Automation.ControlType]::Button)
    $observedApplicationButton = $observedApplication.FindFirst(
        [System.Windows.Automation.TreeScope]::Descendants,
        $buttonCondition)
    Assert-Scena ($null -ne $observedApplicationButton) 'The application result exposes an accessible selection command'
    Invoke-Uia $observedApplicationButton

    $monitorPicker = Wait-ForObject -Probe {
        Find-UiaByName -Root $mainWindow -Name ('Choisir un ' + [char]0x00E9 + 'cran')
    }
    Assert-Scena ($null -ne $monitorPicker) 'Selecting an application opens the monitor choice popup'
    $secondaryMonitor = $null
    $monitorButtons = $mainWindow.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.PropertyCondition]::new(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::Button))
    foreach ($monitorButton in $monitorButtons) {
        if ((Test-UiaVisible $monitorButton) -and $monitorButton.Current.Name -like (([char]0x00C9 + 'cran 2') + '*')) {
            $secondaryMonitor = $monitorButton
            break
        }
    }
    Assert-Scena ($null -ne $secondaryMonitor) 'The monitor popup exposes the second real monitor reported by Windows'
    Invoke-Uia $secondaryMonitor
    $addedPane = Wait-ForObject -Probe {
        $roleButtonCount = Get-UiaCountByNamePrefix -Root $mainWindow -Prefix 'Modifier '
        $removeButton = Find-UiaByName `
            -Root $mainWindow `
            -Name ('Retirer l' + [char]0x2019 + 'application') `
            -ControlType ([System.Windows.Automation.ControlType]::Button) `
            -VisibleOnly $false
        if ($roleButtonCount -gt $roleButtonsBeforeAdd -and $null -ne $removeButton) { $true } else { $null }
    }
    Assert-Scena ([bool]$addedPane) 'The selected application is placed and selected in the chosen monitor preview'

    $rolesBeforeDrop = 3

    $saveButton = Find-UiaByName -Root $mainWindow -Name 'Enregistrer le workspace' -ControlType ([System.Windows.Automation.ControlType]::Button)
    Invoke-Uia $saveButton
    $editorClosedAfterSave = Wait-ForObject -Probe {
        $candidate = Find-UiaByName -Root $mainWindow -Name 'Ajouter une application' -ControlType ([System.Windows.Automation.ControlType]::Button) -VisibleOnly $false
        if (-not (Test-UiaVisible $candidate)) { $true } else { $null }
    }
    Assert-Scena ([bool]$editorClosedAfterSave) 'Saving closes the workspace editor'
    $persistedDroppedRole = Wait-ForObject -Probe {
        try {
            $savedWorkspaces = Get-Content -LiteralPath $script:WorkspacePath -Raw | ConvertFrom-Json
            $savedFixture = $savedWorkspaces.workspaces | Where-Object { $_.id -eq '8b353a30-80f1-41b7-ae0f-7ad60060803f' }
            $savedRoleCount = @($savedFixture.roles).Count
            if ($null -ne $savedFixture -and $savedRoleCount -gt $rolesBeforeDrop) { $true } else { $null }
        }
        catch {
            $null
        }
    }
    Assert-Scena ([bool]$persistedDroppedRole) 'Choosing a monitor and saving persists the application in the workspace document'
    $createButton = Find-UiaByName -Root $mainWindow -Name $createName -ControlType ([System.Windows.Automation.ControlType]::Button)
    Invoke-Uia $createButton
    $newWorkspaceEditor = Wait-ForObject -Probe { Find-UiaByName -Root $mainWindow -Name 'Ajouter une application' }
    Assert-Scena ($null -ne $newWorkspaceEditor) 'Creating a workspace opens an editable, user-owned workspace'
    $deleteWorkspace = Find-UiaByName -Root $mainWindow -Name 'Supprimer le workspace' -ControlType ([System.Windows.Automation.ControlType]::Button)
    Assert-Scena ($null -ne $deleteWorkspace) 'A user-created workspace exposes its delete command'
    Invoke-Uia $deleteWorkspace
    $editorClosedAfterDelete = Wait-ForObject -Probe {
        $candidate = Find-UiaByName -Root $mainWindow -Name 'Ajouter une application' -VisibleOnly $false
        if (-not (Test-UiaVisible $candidate)) { $true } else { $null }
    }
    Assert-Scena ([bool]$editorClosedAfterDelete) 'Deleting the temporary workspace returns to the existing workspace'

    $paletteButton = Find-UiaByName -Root $mainWindow -Name $paletteName -ControlType ([System.Windows.Automation.ControlType]::Button)
    Invoke-Uia $paletteButton
    $commandBox = Wait-ForObject -Probe { Find-UiaByAutomationId -Root $mainWindow -AutomationId 'CommandBox' }
    Assert-Scena ($null -ne $commandBox) 'The command palette opens and focuses its search field'
    $windowRect = $mainWindow.Current.BoundingRectangle
    $outsideX = [int]($windowRect.Left + 36)
    $outsideY = [int]($windowRect.Top + 180)
    $outsideClick = [ScenaUiSmokeNative]::Click($outsideX, $outsideY)
    if (-not $outsideClick) {
        $outsideClick = [ScenaUiSmokeNative]::ClickWindowAtScreenPoint(
            $windowHandle,
            $outsideX,
            $outsideY)
    }
    Assert-Scena $outsideClick 'A native click was delivered outside the command palette'
    $paletteClosed = Wait-ForObject -Probe {
        $candidate = Find-UiaByAutomationId -Root $mainWindow -AutomationId 'CommandBox' -VisibleOnly $false
        if (-not (Test-UiaVisible $candidate)) { $true } else { $null }
    }
    Assert-Scena ([bool]$paletteClosed) 'Clicking outside the search box dismisses the command palette'

    $applyName = 'Appliquer le workspace'
    $applyButton = Find-UiaByName `
        -Root $mainWindow `
        -Name $applyName `
        -ControlType ([System.Windows.Automation.ControlType]::Button)
    Assert-Scena ($null -ne $applyButton) 'The active workspace exposes its apply command'
    Invoke-Uia $applyButton

    $editorWindow = Wait-ForObject -TimeoutMilliseconds 10000 -Probe {
        Get-TestWindowState -TitleFragment $script:EditorWindowTitle
    }
    $terminalWindow = Wait-ForObject -TimeoutMilliseconds 10000 -Probe {
        Get-TestWindowState -TitleFragment $script:TerminalWindowTitle
    }
    Assert-Scena ($null -ne $editorWindow) 'Applying the workspace launches its uniquely identified Command Prompt'
    Assert-Scena ($null -ne $terminalWindow) 'Applying the workspace launches its uniquely identified PowerShell'
    Register-TestAuxiliaryWindow -WindowState $editorWindow -ExpectedProcessName 'cmd'
    Register-TestAuxiliaryWindow -WindowState $terminalWindow -ExpectedProcessName 'powershell'

    $appliedLayout = Wait-ForObject -TimeoutMilliseconds 8000 -Probe {
        $currentEditor = Get-TestWindowState -TitleFragment $script:EditorWindowTitle
        $currentTerminal = Get-TestWindowState -TitleFragment $script:TerminalWindowTitle
        if ($null -ne $currentEditor -and
            $null -ne $currentTerminal -and
            $currentEditor.Rectangle.Left -lt $currentTerminal.Rectangle.Left -and
            (Test-HorizontalAdjacency `
                -LeftRectangle $currentEditor.Rectangle `
                -RightRectangle $currentTerminal.Rectangle)) {
            return [pscustomobject]@{
                Editor = $currentEditor
                Terminal = $currentTerminal
            }
        }

        return $null
    }
    Assert-Scena ($null -ne $appliedLayout) 'Applying the fixture arranges Command Prompt and PowerShell side by side'
    $combinedWidth = $appliedLayout.Editor.Rectangle.Width + $appliedLayout.Terminal.Rectangle.Width
    Assert-Scena (
        [Math]::Abs(
            $appliedLayout.Editor.Rectangle.Width - $appliedLayout.Terminal.Rectangle.Width) -le
        [Math]::Max(60, $combinedWidth * 0.15)) `
        'Equal workspace weights produce two comparably sized desktop panes'

    $beforeEditor = $appliedLayout.Editor.Rectangle
    $beforeTerminal = $appliedLayout.Terminal.Rectangle
    $editorHandle = $appliedLayout.Editor.Handle
    Assert-Scena ($editorHandle -ne [IntPtr]::Zero) 'The applied Command Prompt exposes a native window handle'
    [ScenaUiSmokeNative]::SetForegroundWindow($editorHandle) | Out-Null
    [ScenaUiSmokeNative]::Click(
        [int]($beforeEditor.Left + [Math]::Min(160, $beforeEditor.Width / 3)),
        [int]($beforeEditor.Top + 16)) | Out-Null
    $editorFocused = Wait-ForObject -TimeoutMilliseconds 3000 -Probe {
        if ([ScenaUiSmokeNative]::GetForegroundWindow() -eq $editorHandle) { $true } else { $null }
    }
    Assert-Scena ([bool]$editorFocused) 'The left desktop pane can receive native focus before resizing'

    $resizeDistance = [Math]::Min(96, [Math]::Max(48, $beforeTerminal.Width / 5))
    $desktopDividerDragged = [ScenaUiSmokeNative]::Drag(
        [int]($beforeEditor.Right - 1),
        [int]($beforeEditor.Top + ($beforeEditor.Height / 2)),
        [int]($beforeEditor.Right - 1 + $resizeDistance),
        [int]($beforeEditor.Top + ($beforeEditor.Height / 2)))
    Assert-Scena $desktopDividerDragged 'A native drag was delivered to the shared desktop boundary'

    $resizedLayout = Wait-ForObject -TimeoutMilliseconds 8000 -Probe {
        $currentEditor = Get-TestWindowState -TitleFragment $script:EditorWindowTitle
        $currentTerminal = Get-TestWindowState -TitleFragment $script:TerminalWindowTitle
        if ($null -eq $currentEditor -or $null -eq $currentTerminal) {
            return $null
        }

        $editorGrowth = $currentEditor.Rectangle.Right - $beforeEditor.Right
        $terminalShift = $currentTerminal.Rectangle.Left - $beforeTerminal.Left
        $rightEdgeDrift = [Math]::Abs($currentTerminal.Rectangle.Right - $beforeTerminal.Right)
        if ($editorGrowth -ge 24 -and
            $terminalShift -ge 24 -and
            $rightEdgeDrift -le 24 -and
            (Test-HorizontalAdjacency `
                -LeftRectangle $currentEditor.Rectangle `
                -RightRectangle $currentTerminal.Rectangle)) {
            return [pscustomobject]@{
                Editor = $currentEditor
                Terminal = $currentTerminal
            }
        }

        return $null
    }
    Assert-Scena ($null -ne $resizedLayout) 'Resizing one desktop pane moves the shared boundary and adapts its neighbour'
    Assert-Scena (
        $resizedLayout.Editor.Rectangle.Width -gt $beforeEditor.Width -and
        $resizedLayout.Terminal.Rectangle.Width -lt $beforeTerminal.Width) `
        'The two real application widths evolve in opposite directions'

    [ScenaUiSmokeNative]::SetForegroundWindow($editorHandle) | Out-Null
    [ScenaUiSmokeNative]::Click(
        [int]($resizedLayout.Editor.Rectangle.Left + [Math]::Min(160, $resizedLayout.Editor.Rectangle.Width / 3)),
        [int]($resizedLayout.Editor.Rectangle.Top + 16)) | Out-Null
    $returnWindowReady = Wait-ForObject -TimeoutMilliseconds 3000 -Probe {
        if ([ScenaUiSmokeNative]::GetForegroundWindow() -eq $editorHandle) { $true } else { $null }
    }
    Assert-Scena ([bool]$returnWindowReady) 'The intervention test starts from the Command Prompt context'
    $returnHandle = [ScenaUiSmokeNative]::GetForegroundWindow()

    $interventionOpened = [ScenaUiSmokeNative]::PressChord(0x11, 0x87)
    Assert-Scena $interventionOpened 'Ctrl+F24 was delivered through native keyboard input'
    $notesWindow = Wait-ForObject -TimeoutMilliseconds 10000 -Probe {
        $candidate = Get-TestWindowState -TitleFragment $script:NoteTitleToken
        if ($null -ne $candidate -and
            $candidate.Handle -ne [IntPtr]::Zero -and
            [ScenaUiSmokeNative]::IsWindowVisible($candidate.Handle)) {
            return $candidate
        }

        return $null
    }
    if ($null -eq $notesWindow) {
        $visibleNames = $mainWindow.FindAll(
            [System.Windows.Automation.TreeScope]::Descendants,
            [System.Windows.Automation.Condition]::TrueCondition) |
            ForEach-Object {
                try {
                    if (-not $_.Current.IsOffscreen -and -not [string]::IsNullOrWhiteSpace($_.Current.Name)) {
                        $_.Current.Name
                    }
                }
                catch {
                    # Ignore stale UI Automation elements while collecting diagnostics.
                }
            } |
            Sort-Object -Unique
        Write-Host "[DIAGNOSTIC] Visible Scena UI names: $($visibleNames -join ' | ')" -ForegroundColor Yellow
    }
    Assert-Scena ($null -ne $notesWindow) 'The configurable Ctrl+F24 intervention opens its uniquely identified Quick Notes window'
    Register-TestAuxiliaryWindow -WindowState $notesWindow -ExpectedProcessName 'cmd'
    $notesFocused = Wait-ForObject -TimeoutMilliseconds 3000 -Probe {
        if ([ScenaUiSmokeNative]::GetForegroundWindow() -eq $notesWindow.Handle) { $true } else { $null }
    }
    Assert-Scena ([bool]$notesFocused) 'The opened intervention receives keyboard focus'

    $interventionClosed = [ScenaUiSmokeNative]::PressChord(0x11, 0x87)
    Assert-Scena $interventionClosed 'The same configurable shortcut was delivered a second time'
    $interventionRestoredContext = Wait-ForObject -TimeoutMilliseconds 5000 -Probe {
        if (-not [ScenaUiSmokeNative]::IsWindowVisible($notesWindow.Handle) -and
            [ScenaUiSmokeNative]::GetForegroundWindow() -eq $returnHandle) {
            return $true
        }

        return $null
    }
    Assert-Scena ([bool]$interventionRestoredContext) 'The second Ctrl+F24 hides Quick Notes and restores the exact previous window'

    Update-OwnedAgentIds
    if ($AllowExistingAgent -and $script:OwnedAgentIds.Count -eq 0) {
        Write-Skip 'The desktop reused the preserved Scena agent; no owned child agent was expected.'
    }
    else {
        Assert-Scena ($script:OwnedAgentIds.Count -gt 0) 'Scena started an owned Rust agent for this isolated run'
    }
    Assert-Scena ([ScenaUiSmokeNative]::PostMessage($windowHandle, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)) 'WM_CLOSE was delivered to Scena'
    $hidden = Wait-ForObject -TimeoutMilliseconds 5000 -Probe {
        if (-not [ScenaUiSmokeNative]::IsWindowVisible($windowHandle)) { $true } else { $null }
    }
    $script:DesktopProcess.Refresh()
    Assert-Scena ([bool]$hidden -and -not $script:DesktopProcess.HasExited) 'Closing the window hides Scena to the tray without ending the process'

    if ($SkipTrayQuit) {
        Write-Skip 'Tray Quit was disabled by -SkipTrayQuit; cleanup will stop only this test run.'
    }
    else {
        Invoke-TrayQuit -WindowHandle $windowHandle
        $desktopExited = Wait-ForObject -TimeoutMilliseconds 10000 -Probe {
            $script:DesktopProcess.Refresh()
            if ($script:DesktopProcess.HasExited) { $true } else { $null }
        }
        Assert-Scena ([bool]$desktopExited) 'Quitter Scena from the real tray menu ends the desktop process'
        $agentsExited = Wait-ForObject -TimeoutMilliseconds 10000 -Probe {
            $remaining = @($script:OwnedAgentIds | Where-Object {
                $null -ne (Get-Process -Id $_ -ErrorAction SilentlyContinue)
            })
            if ($remaining.Count -eq 0) { $true } else { $null }
        }
        Assert-Scena ([bool]$agentsExited) 'Tray Quit ends every agent process owned by this Scena run'
    }

    $exitCode = 0
}
catch {
    $script:Failures++
    Write-Host "[FAIL] $($_.Exception.Message)" -ForegroundColor Red
    Write-Host $_.ScriptStackTrace -ForegroundColor DarkRed
}
finally {
    Stop-TestProcesses
    try {
        Restore-UserState
        if ($null -ne $script:RunValueBackup) {
            Write-Host '[CLEANUP] User workspaces and startup registry state restored.' -ForegroundColor Cyan
        }
    }
    catch {
        $exitCode = 1
        $script:Failures++
        Write-Host "[FAIL] Cleanup could not restore user state: $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host "[SUMMARY] $($script:Passed) passed, $($script:Failures) failed." -ForegroundColor Cyan
exit $exitCode
