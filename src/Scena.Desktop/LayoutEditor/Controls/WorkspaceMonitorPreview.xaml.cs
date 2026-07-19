using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Scena.Desktop.LayoutEditor.Events;
using Scena.Desktop.Themes;
using Scena.Desktop.Workspaces.Editing;
using Scena.Desktop.Workspaces.LayoutDesign;

namespace Scena.Desktop.LayoutEditor.Controls;

public sealed partial class WorkspaceMonitorPreview : UserControl
{
    public static readonly DependencyProperty PreviewProperty = DependencyProperty.Register(
        nameof(Preview),
        typeof(WorkspaceMonitorPreviewViewModel),
        typeof(WorkspaceMonitorPreview),
        new PropertyMetadata(null, OnPreviewChanged));

    public static readonly DependencyProperty IsInteractiveProperty = DependencyProperty.Register(
        nameof(IsInteractive),
        typeof(bool),
        typeof(WorkspaceMonitorPreview),
        new PropertyMetadata(false, OnVisualPropertyChanged));

    private readonly HashSet<WorkspaceRoleEditorViewModel> _subscribedRoles = [];

    public WorkspaceMonitorPreview()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public event EventHandler<WorkspaceRoleSelectedEventArgs>? RoleSelected;

    public WorkspaceMonitorPreviewViewModel? Preview
    {
        get => GetValue(PreviewProperty) as WorkspaceMonitorPreviewViewModel;
        set => SetValue(PreviewProperty, value);
    }

    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    private static void OnPreviewChanged(DependencyObject sender, DependencyPropertyChangedEventArgs eventArgs)
    {
        _ = eventArgs;
        WorkspaceMonitorPreview preview = (WorkspaceMonitorPreview)sender;
        preview.RefreshSubscriptions();
        preview.Render();
    }

    private static void OnVisualPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs eventArgs)
    {
        _ = eventArgs;
        ((WorkspaceMonitorPreview)sender).Render();
    }

    private void OnLoaded(object sender, RoutedEventArgs eventArgs)
    {
        _ = sender;
        _ = eventArgs;
        RefreshSubscriptions();
        Render();
    }

    private void OnUnloaded(object sender, RoutedEventArgs eventArgs)
    {
        _ = sender;
        _ = eventArgs;
        foreach (WorkspaceRoleEditorViewModel role in _subscribedRoles)
        {
            role.PropertyChanged -= OnRolePropertyChanged;
        }

        _subscribedRoles.Clear();
    }

    private void RefreshSubscriptions()
    {
        foreach (WorkspaceRoleEditorViewModel role in _subscribedRoles)
        {
            role.PropertyChanged -= OnRolePropertyChanged;
        }

        _subscribedRoles.Clear();
        if (Preview is null)
        {
            return;
        }

        foreach (WorkspaceRoleEditorViewModel role in Preview.Panes.Select(pane => pane.Role))
        {
            role.PropertyChanged += OnRolePropertyChanged;
            _subscribedRoles.Add(role);
        }
    }

    private void OnRolePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        _ = sender;
        _ = eventArgs;
        Render();
    }

    private void Render()
    {
        PaneCanvas.Children.Clear();

        if (Preview is null || Preview.Panes.Count == 0)
        {
            EmptyState.Visibility = Visibility.Visible;
            return;
        }

        EmptyState.Visibility = Visibility.Collapsed;
        if (Surface.ActualWidth <= 0D || Surface.ActualHeight <= 0D)
        {
            return;
        }

        const double gap = 3D;
        foreach (WorkspacePanePreviewViewModel pane in Preview.Panes)
        {
            FrameworkElement tile = CreateTile(pane.Role);
            double left = pane.Bounds.X * Surface.ActualWidth;
            double top = pane.Bounds.Y * Surface.ActualHeight;
            tile.Width = Math.Max(1D, (pane.Bounds.Width * Surface.ActualWidth) - (gap * 2D));
            tile.Height = Math.Max(1D, (pane.Bounds.Height * Surface.ActualHeight) - (gap * 2D));
            Canvas.SetLeft(tile, left + gap);
            Canvas.SetTop(tile, top + gap);
            PaneCanvas.Children.Add(tile);
        }
    }

    private void OnSurfaceSizeChanged(object sender, SizeChangedEventArgs eventArgs)
    {
        _ = sender;
        _ = eventArgs;
        Render();
    }

    private FrameworkElement CreateTile(WorkspaceRoleEditorViewModel role)
    {
        StackPanel content = new()
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 4,
        };
        Grid iconHost = new()
        {
            Width = 26,
            Height = 26,
        };
        iconHost.Children.Add(new SymbolIcon(Symbol.AllApps));
        iconHost.Children.Add(new Image
        {
            Source = role.Icon as ImageSource,
            Stretch = Stretch.Uniform,
        });
        content.Children.Add(iconHost);
        content.Children.Add(new TextBlock
        {
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Text = role.DisplayName,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });

        if (IsInteractive)
        {
            Button button = new()
            {
                Background = LiquidGlassBrushes.PlacementTile,
                BorderBrush = LiquidGlassBrushes.Stroke,
                BorderThickness = new Thickness(1),
                Content = content,
                CornerRadius = new CornerRadius(4),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                Tag = role,
            };
            button.Click += OnTileClick;
            AutomationProperties.SetName(button, $"Modifier {role.DisplayName}");
            return button;
        }

        Border border = new()
        {
            Background = LiquidGlassBrushes.PlacementTile,
            BorderBrush = LiquidGlassBrushes.Stroke,
            BorderThickness = new Thickness(1),
            Child = content,
            CornerRadius = new CornerRadius(4),
        };
        AutomationProperties.SetName(border, role.DisplayName);
        return border;
    }

    private void OnTileClick(object sender, RoutedEventArgs eventArgs)
    {
        _ = eventArgs;
        if (sender is Button { Tag: WorkspaceRoleEditorViewModel role })
        {
            RoleSelected?.Invoke(this, new WorkspaceRoleSelectedEventArgs(role));
        }
    }
}
