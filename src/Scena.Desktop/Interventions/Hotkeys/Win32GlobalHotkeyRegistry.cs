using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using Scena.Desktop.Interventions.Hotkeys.Interop;
using Scena.Desktop.Interventions.Hotkeys.Mapping;
using Scena.Workspaces.Interventions;

namespace Scena.Desktop.Interventions.Hotkeys;

public sealed class Win32GlobalHotkeyRegistry : IGlobalHotkeyRegistry
{
    private const uint HotkeyMessage = 0x0312;
    private const uint NonClientDestroyMessage = 0x0082;
    private const uint NoRepeatModifier = 0x4000;
    private const nuint SubclassIdentifier = 0x5343484B;
    private const int MaximumHotkeyIdentifier = 0xBFFF;
    private const ShortcutModifiers AllowedModifiers =
        ShortcutModifiers.Alt |
        ShortcutModifiers.Control |
        ShortcutModifiers.Shift |
        ShortcutModifiers.Windows;

    private readonly IShortcutKeyMapper _keyMapper;
    private readonly HotkeyNativeMethods.SubclassProcedure _subclassProcedure;
    private readonly Dictionary<KeyboardShortcut, Registration> _registrationsByShortcut = [];
    private readonly Dictionary<int, KeyboardShortcut> _shortcutsByIdentifier = [];
    private nint _windowHandle;
    private int _nextIdentifier = 1;
    private bool _attached;
    private bool _disposed;

    public Win32GlobalHotkeyRegistry(IShortcutKeyMapper keyMapper)
    {
        _keyMapper = keyMapper ?? throw new ArgumentNullException(nameof(keyMapper));
        _subclassProcedure = HandleWindowMessage;
    }

    public event EventHandler<GlobalHotkeyFiredEventArgs>? HotkeyFired;

    public IReadOnlyCollection<KeyboardShortcut> RegisteredShortcuts =>
        _registrationsByShortcut.Keys.ToArray();

    public void Attach(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        ThrowIfDisposed();
        if (_attached)
        {
            throw new InvalidOperationException("The global hotkey registry is already attached to a window.");
        }

        nint windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(window);
        if (windowHandle == 0)
        {
            throw new InvalidOperationException("Scena cannot register global hotkeys before the window handle exists.");
        }

        if (!HotkeyNativeMethods.SetWindowSubclass(windowHandle, _subclassProcedure, SubclassIdentifier, 0))
        {
            throw new Win32Exception(
                Marshal.GetLastWin32Error(),
                "Scena could not observe global hotkey messages on its window.");
        }

        _windowHandle = windowHandle;
        _attached = true;
    }

    public void Replace(IEnumerable<KeyboardShortcut> shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);
        ThrowIfDisposed();
        EnsureAttached();

        Dictionary<KeyboardShortcut, uint> requested = ValidateAndMap(shortcuts);
        List<Registration> newlyRegistered = [];

        try
        {
            foreach ((KeyboardShortcut shortcut, uint virtualKey) in requested)
            {
                if (_registrationsByShortcut.ContainsKey(shortcut))
                {
                    continue;
                }

                int identifier = AllocateIdentifier();
                uint modifiers = (uint)shortcut.Modifiers | NoRepeatModifier;
                if (!HotkeyNativeMethods.RegisterHotKey(_windowHandle, identifier, modifiers, virtualKey))
                {
                    throw new Win32Exception(
                        Marshal.GetLastWin32Error(),
                        $"The shortcut '{shortcut}' is already reserved by Windows or another application.");
                }

                newlyRegistered.Add(new Registration(identifier, shortcut));
            }
        }
        catch
        {
            RollBack(newlyRegistered);
            throw;
        }

        foreach (Registration registration in newlyRegistered)
        {
            Add(registration);
        }

        RemoveShortcutsMissingFrom(requested.Keys);
    }

    public void Clear()
    {
        ThrowIfDisposed();
        UnregisterAll(throwOnFailure: true);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        UnregisterAll(throwOnFailure: false);
        if (_attached)
        {
            HotkeyNativeMethods.RemoveWindowSubclass(_windowHandle, _subclassProcedure, SubclassIdentifier);
        }

        _windowHandle = 0;
        _attached = false;
        _registrationsByShortcut.Clear();
        _shortcutsByIdentifier.Clear();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private Dictionary<KeyboardShortcut, uint> ValidateAndMap(IEnumerable<KeyboardShortcut> shortcuts)
    {
        Dictionary<KeyboardShortcut, uint> mapped = [];
        foreach (KeyboardShortcut shortcut in shortcuts)
        {
            if (shortcut is null)
            {
                throw new ArgumentException("A global shortcut collection cannot contain null entries.", nameof(shortcuts));
            }

            if ((shortcut.Modifiers & ~AllowedModifiers) != 0)
            {
                throw new ArgumentException(
                    $"The shortcut '{shortcut}' contains unsupported modifier flags.",
                    nameof(shortcuts));
            }

            if (!_keyMapper.TryMap(shortcut.Key, out uint virtualKey))
            {
                throw new ArgumentException(
                    $"The key '{shortcut.Key}' in shortcut '{shortcut}' cannot be mapped to a Windows key.",
                    nameof(shortcuts));
            }

            if (!mapped.TryAdd(shortcut, virtualKey))
            {
                throw new ArgumentException(
                    $"The shortcut '{shortcut}' is configured more than once.",
                    nameof(shortcuts));
            }
        }

        return mapped;
    }

    private int AllocateIdentifier()
    {
        for (int attempt = 0; attempt < MaximumHotkeyIdentifier; attempt++)
        {
            int candidate = _nextIdentifier;
            _nextIdentifier = _nextIdentifier == MaximumHotkeyIdentifier ? 1 : _nextIdentifier + 1;
            if (!_shortcutsByIdentifier.ContainsKey(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Scena has exhausted the Windows global hotkey identifier range.");
    }

    private void Add(Registration registration)
    {
        _registrationsByShortcut.Add(registration.Shortcut, registration);
        _shortcutsByIdentifier.Add(registration.Identifier, registration.Shortcut);
    }

    private void RemoveShortcutsMissingFrom(IEnumerable<KeyboardShortcut> requestedShortcuts)
    {
        HashSet<KeyboardShortcut> requested = [.. requestedShortcuts];
        Registration[] obsolete = _registrationsByShortcut.Values
            .Where(registration => !requested.Contains(registration.Shortcut))
            .ToArray();

        foreach (Registration registration in obsolete)
        {
            if (!HotkeyNativeMethods.UnregisterHotKey(_windowHandle, registration.Identifier))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    $"Scena could not unregister the shortcut '{registration.Shortcut}'.");
            }

            Remove(registration);
        }
    }

    private void UnregisterAll(bool throwOnFailure)
    {
        List<Win32Exception> errors = [];
        foreach (Registration registration in _registrationsByShortcut.Values.ToArray())
        {
            if (_attached && !HotkeyNativeMethods.UnregisterHotKey(_windowHandle, registration.Identifier))
            {
                errors.Add(new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    $"Scena could not unregister the shortcut '{registration.Shortcut}'."));
                continue;
            }

            Remove(registration);
        }

        if (throwOnFailure && errors.Count > 0)
        {
            throw errors[0];
        }
    }

    private void RollBack(IEnumerable<Registration> registrations)
    {
        foreach (Registration registration in registrations)
        {
            HotkeyNativeMethods.UnregisterHotKey(_windowHandle, registration.Identifier);
        }
    }

    private void Remove(Registration registration)
    {
        _registrationsByShortcut.Remove(registration.Shortcut);
        _shortcutsByIdentifier.Remove(registration.Identifier);
    }

    private nint HandleWindowMessage(
        nint windowHandle,
        uint message,
        nint wordParameter,
        nint longParameter,
        nuint subclassId,
        nuint referenceData)
    {
        try
        {
            if (message == HotkeyMessage &&
                _shortcutsByIdentifier.TryGetValue(unchecked((int)wordParameter.ToInt64()), out KeyboardShortcut? shortcut))
            {
                HotkeyFired?.Invoke(this, new GlobalHotkeyFiredEventArgs(shortcut));
                return 0;
            }

            if (message == NonClientDestroyMessage)
            {
                UnregisterAll(throwOnFailure: false);
                HotkeyNativeMethods.RemoveWindowSubclass(windowHandle, _subclassProcedure, SubclassIdentifier);
                _windowHandle = 0;
                _attached = false;
                _registrationsByShortcut.Clear();
                _shortcutsByIdentifier.Clear();
            }
        }
        catch (Exception)
        {
            // Exceptions must never cross the unmanaged window-procedure boundary.
        }

        return HotkeyNativeMethods.DefSubclassProc(windowHandle, message, wordParameter, longParameter);
    }

    private void EnsureAttached()
    {
        if (!_attached)
        {
            throw new InvalidOperationException("Attach the global hotkey registry to the Scena window before registering shortcuts.");
        }
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

    private sealed record Registration(int Identifier, KeyboardShortcut Shortcut);
}
