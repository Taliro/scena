using System.ComponentModel;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Scena.Desktop.Palette;
using Scena.Desktop.Localization;
using Windows.Graphics;
using Windows.System;

namespace Scena.Desktop.Shell.Switcher;

public sealed partial class WorkspaceSwitcherWindow : Window, IWorkspaceSwitcher, IDisposable
{
    private const int WindowWidth = 620;
    private const int WindowHeight = 430;
    private readonly CommandPaletteViewModel _palette;
    private readonly ITextLocalizer _text;
    private bool _visible;
    private bool _disposed;

    public WorkspaceSwitcherWindow(CommandPaletteViewModel palette, ITextLocalizer text)
    {
        _palette = palette;
        _text = text;
        InitializeComponent();
        Root.DataContext = palette;
        ConfigureWindow();
        _palette.PropertyChanged += OnPalettePropertyChanged;
        Activated += OnWindowActivated;
        AppWindow.Closing += OnWindowClosing;
    }

    public async Task ToggleAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_visible)
        {
            _palette.Close();
            return;
        }

        Task open = _palette.OpenAsync(cancellationToken);
        CenterOnCurrentDisplay();
        _visible = true;
        AppWindow.Show(activateWindow: true);
        Activate();
        _ = SwitcherNativeMethods.SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
        SearchBox.Focus(FocusState.Programmatic);
        await open;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _palette.PropertyChanged -= OnPalettePropertyChanged;
        Activated -= OnWindowActivated;
        AppWindow.Closing -= OnWindowClosing;
        Close();
        GC.SuppressFinalize(this);
    }

    private void ConfigureWindow()
    {
        Title = _text["SwitcherWindowTitle"];
        AppWindow.Resize(new SizeInt32(WindowWidth, WindowHeight));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsAlwaysOnTop = true;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.IsResizable = false;
            presenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: false);
        }
    }

    private void CenterOnCurrentDisplay()
    {
        DisplayArea display = GetCurrentDisplay();
        RectInt32 workArea = display.WorkArea;
        int left = workArea.X + Math.Max(0, (workArea.Width - WindowWidth) / 2);
        int top = workArea.Y + Math.Max(0, (workArea.Height - WindowHeight) / 2);
        AppWindow.MoveAndResize(new RectInt32(left, top, WindowWidth, WindowHeight));
    }

    private static DisplayArea GetCurrentDisplay()
    {
        if (SwitcherNativeMethods.GetCursorPos(out SwitcherNativeMethods.Point cursor))
        {
            return DisplayArea.GetFromPoint(
                new PointInt32(cursor.X, cursor.Y),
                DisplayAreaFallback.Primary);
        }

        return DisplayArea.Primary;
    }

    private async void OnResultClick(object sender, ItemClickEventArgs args)
    {
        _ = sender;
        if (args.ClickedItem is PaletteItemViewModel selected)
        {
            _palette.SelectedResult = selected;
            await _palette.ActivateSelectedAsync();
        }
    }

    private async void OnRootKeyDown(object sender, KeyRoutedEventArgs args)
    {
        _ = sender;
        if (args.Key == VirtualKey.Escape)
        {
            _palette.Close();
            args.Handled = true;
        }
        else if (args.Key == VirtualKey.Down)
        {
            _palette.MoveSelection(1);
            ResultsList.ScrollIntoView(_palette.SelectedResult);
            args.Handled = true;
        }
        else if (args.Key == VirtualKey.Up)
        {
            _palette.MoveSelection(-1);
            ResultsList.ScrollIntoView(_palette.SelectedResult);
            args.Handled = true;
        }
        else if (args.Key == VirtualKey.Enter)
        {
            await _palette.ActivateSelectedAsync();
            args.Handled = true;
        }
    }

    private void OnPalettePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;
        if (args.PropertyName == nameof(CommandPaletteViewModel.IsOpen) && !_palette.IsOpen)
        {
            Hide();
        }
    }

    private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
    {
        _ = sender;
        if (_visible && args.WindowActivationState == WindowActivationState.Deactivated)
        {
            _palette.Close();
        }
    }

    private void OnWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        args.Cancel = true;
        _palette.Close();
    }

    private void Hide()
    {
        if (!_visible)
        {
            return;
        }

        _visible = false;
        AppWindow.Hide();
    }
}
