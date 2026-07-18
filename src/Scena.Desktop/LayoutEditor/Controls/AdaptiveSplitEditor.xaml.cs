using System.ComponentModel;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Scena.Desktop.LayoutEditor.Events;
using Scena.Desktop.LayoutEditor.ViewModels;
using Scena.Desktop.Themes;
using Scena.Layouts.Split.Model;
using Scena.Layouts.Split.Resizing;
using Scena.Scenes.Model;

namespace Scena.Desktop.LayoutEditor.Controls;

public sealed partial class AdaptiveSplitEditor : UserControl
{
    private static readonly ISplitResizeStrategy DefaultResizeStrategy = new AdjacentPaneResizeStrategy();

    public static readonly DependencyProperty MonitorProperty = DependencyProperty.Register(
        nameof(Monitor),
        typeof(SplitMonitorViewModel),
        typeof(AdaptiveSplitEditor),
        new PropertyMetadata(null, OnMonitorChanged));

    public static readonly DependencyProperty PaneTemplateProperty = DependencyProperty.Register(
        nameof(PaneTemplate),
        typeof(DataTemplate),
        typeof(AdaptiveSplitEditor),
        new PropertyMetadata(null, OnVisualPropertyChanged));

    public static readonly DependencyProperty DividerThicknessProperty = DependencyProperty.Register(
        nameof(DividerThickness),
        typeof(double),
        typeof(AdaptiveSplitEditor),
        new PropertyMetadata(8D, OnVisualPropertyChanged));

    private readonly Dictionary<RoleId, TextBlock> _extentLabels = [];
    private ISplitResizeStrategy _resizeStrategy = DefaultResizeStrategy;
    private uint? _dragPointerId;
    private int _dragDividerIndex = -1;
    private double _previousPointerPosition;

    public AdaptiveSplitEditor()
    {
        InitializeComponent();
    }

    public AdaptiveSplitEditor(ISplitResizeStrategy resizeStrategy)
        : this()
    {
        ResizeStrategy = resizeStrategy;
    }

    public event EventHandler<SplitLayoutChangedEventArgs>? LayoutChanged;

    public SplitMonitorViewModel? Monitor
    {
        get => GetValue(MonitorProperty) as SplitMonitorViewModel;
        set => SetValue(MonitorProperty, value);
    }

    public ISplitResizeStrategy ResizeStrategy
    {
        get => _resizeStrategy;
        set => _resizeStrategy = value ?? throw new ArgumentNullException(nameof(value));
    }

    public DataTemplate? PaneTemplate
    {
        get => (DataTemplate?)GetValue(PaneTemplateProperty);
        set => SetValue(PaneTemplateProperty, value);
    }

    public double DividerThickness
    {
        get => (double)GetValue(DividerThicknessProperty);
        set => SetValue(DividerThicknessProperty, value);
    }

    public AdaptiveSplitLayout? Layout => Monitor?.Layout;

    public Action<AdaptiveSplitLayout>? LayoutChangedCallback { get; set; }

    private static void OnMonitorChanged(DependencyObject sender, DependencyPropertyChangedEventArgs eventArgs)
    {
        AdaptiveSplitEditor editor = (AdaptiveSplitEditor)sender;
        if (eventArgs.OldValue is SplitMonitorViewModel previousMonitor)
        {
            previousMonitor.PropertyChanged -= editor.OnMonitorPropertyChanged;
        }

        if (eventArgs.NewValue is SplitMonitorViewModel monitor)
        {
            monitor.PropertyChanged += editor.OnMonitorPropertyChanged;
        }

        editor.Render();
    }

    private static void OnVisualPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs eventArgs)
    {
        _ = eventArgs;
        ((AdaptiveSplitEditor)sender).Render();
    }

    private void OnMonitorPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == nameof(SplitMonitorViewModel.Layout))
        {
            ApplyPaneExtents();
        }
    }

    private void Render()
    {
        EndDrag();
        Surface.Children.Clear();
        Surface.ColumnDefinitions.Clear();
        Surface.RowDefinitions.Clear();
        _extentLabels.Clear();

        if (Monitor is null)
        {
            return;
        }

        EnsureDividerThicknessIsValid();
        for (int index = 0; index < Monitor.Panes.Count; index++)
        {
            AddPane(Monitor.Panes[index], index);
            if (index < Monitor.Panes.Count - 1)
            {
                AddDivider(index);
            }
        }
    }

    private void AddPane(SplitPaneViewModel pane, int index)
    {
        FrameworkElement content = PaneTemplate is null
            ? CreateDefaultPane(pane)
            : new ContentPresenter { Content = pane, ContentTemplate = PaneTemplate };

        if (Monitor!.Orientation == SplitOrientation.Horizontal)
        {
            Surface.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(pane.StarExtent, GridUnitType.Star) });
            Grid.SetColumn(content, index * 2);
        }
        else
        {
            Surface.RowDefinitions.Add(new RowDefinition { Height = new GridLength(pane.StarExtent, GridUnitType.Star) });
            Grid.SetRow(content, index * 2);
        }

        Surface.Children.Add(content);
    }

    private Border CreateDefaultPane(SplitPaneViewModel pane)
    {
        TextBlock extentLabel = new()
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            Foreground = LiquidGlassBrushes.SecondaryText,
            Text = pane.ExtentPercentage,
        };
        _extentLabels.Add(pane.RoleId, extentLabel);

        Grid header = new();
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        header.Children.Add(new TextBlock
        {
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Text = pane.DisplayName,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        Grid.SetColumn(extentLabel, 1);
        header.Children.Add(extentLabel);

        Border paneSurface = new()
        {
            Background = LiquidGlassBrushes.Card,
            BorderBrush = LiquidGlassBrushes.Stroke,
            BorderThickness = new Thickness(1),
            Child = header,
            CornerRadius = new CornerRadius(4),
            Margin = new Thickness(2),
            Padding = new Thickness(12),
        };
        AutomationProperties.SetName(paneSurface, pane.DisplayName);
        return paneSurface;
    }

    private void AddDivider(int dividerIndex)
    {
        bool isHorizontal = Monitor!.Orientation == SplitOrientation.Horizontal;
        Border grabber = new()
        {
            Background = LiquidGlassBrushes.StrokeStrong,
            CornerRadius = new CornerRadius(1),
            HorizontalAlignment = isHorizontal ? HorizontalAlignment.Center : HorizontalAlignment.Stretch,
            VerticalAlignment = isHorizontal ? VerticalAlignment.Stretch : VerticalAlignment.Center,
            Width = isHorizontal ? 2D : double.NaN,
            Height = isHorizontal ? double.NaN : 2D,
        };
        Border divider = new()
        {
            Background = new SolidColorBrush(Colors.Transparent),
            Child = grabber,
            Tag = dividerIndex,
        };
        AutomationProperties.SetName(divider, $"Redimensionner les panneaux {dividerIndex + 1} et {dividerIndex + 2}");
        divider.PointerPressed += OnDividerPointerPressed;
        divider.PointerMoved += OnDividerPointerMoved;
        divider.PointerReleased += OnDividerPointerReleased;
        divider.PointerCanceled += OnDividerPointerCanceled;
        divider.PointerCaptureLost += OnDividerPointerCaptureLost;

        if (isHorizontal)
        {
            Surface.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(DividerThickness) });
            Grid.SetColumn(divider, dividerIndex * 2 + 1);
        }
        else
        {
            Surface.RowDefinitions.Add(new RowDefinition { Height = new GridLength(DividerThickness) });
            Grid.SetRow(divider, dividerIndex * 2 + 1);
        }

        Surface.Children.Add(divider);
    }

    private void OnDividerPointerPressed(object sender, PointerRoutedEventArgs eventArgs)
    {
        Border divider = (Border)sender;
        if (divider.Tag is not int dividerIndex || !divider.CapturePointer(eventArgs.Pointer))
        {
            return;
        }

        _dragPointerId = eventArgs.Pointer.PointerId;
        _dragDividerIndex = dividerIndex;
        _previousPointerPosition = GetAxisPosition(eventArgs);
        eventArgs.Handled = true;
    }

    private void OnDividerPointerMoved(object sender, PointerRoutedEventArgs eventArgs)
    {
        if (_dragPointerId != eventArgs.Pointer.PointerId || Monitor is null)
        {
            return;
        }

        double currentPosition = GetAxisPosition(eventArgs);
        double requestedPixels = currentPosition - _previousPointerPosition;
        _previousPointerPosition = currentPosition;
        double paneLength = GetPaneLength();
        if (paneLength <= 0D || !double.IsFinite(requestedPixels))
        {
            return;
        }

        double normalizedDelta = requestedPixels / paneLength;
        if (!double.IsFinite(normalizedDelta))
        {
            return;
        }

        decimal requestedDelta = Convert.ToDecimal(normalizedDelta);
        AdaptiveSplitLayout previousLayout = Monitor.Layout;
        SplitResizeResult result = Monitor.Resize(ResizeStrategy, _dragDividerIndex, requestedDelta);
        if (result.AppliedDelta != 0m)
        {
            ApplyPaneExtents();
            SplitLayoutChangedEventArgs change = new(previousLayout, result, _dragDividerIndex);
            LayoutChanged?.Invoke(this, change);
            LayoutChangedCallback?.Invoke(result.Layout);
        }

        eventArgs.Handled = true;
    }

    private void OnDividerPointerReleased(object sender, PointerRoutedEventArgs eventArgs)
    {
        if (_dragPointerId != eventArgs.Pointer.PointerId)
        {
            return;
        }

        ((UIElement)sender).ReleasePointerCapture(eventArgs.Pointer);
        EndDrag();
        eventArgs.Handled = true;
    }

    private void OnDividerPointerCanceled(object sender, PointerRoutedEventArgs eventArgs)
    {
        _ = sender;
        _ = eventArgs;
        EndDrag();
    }

    private void OnDividerPointerCaptureLost(object sender, PointerRoutedEventArgs eventArgs)
    {
        _ = sender;
        _ = eventArgs;
        EndDrag();
    }

    private double GetAxisPosition(PointerRoutedEventArgs eventArgs)
    {
        Windows.Foundation.Point position = eventArgs.GetCurrentPoint(Surface).Position;
        return Monitor!.Orientation == SplitOrientation.Horizontal ? position.X : position.Y;
    }

    private double GetPaneLength()
    {
        double totalLength = Monitor!.Orientation == SplitOrientation.Horizontal
            ? Surface.ActualWidth
            : Surface.ActualHeight;
        return totalLength - DividerThickness * (Monitor.Panes.Count - 1);
    }

    private void ApplyPaneExtents()
    {
        if (Monitor is null)
        {
            return;
        }

        for (int index = 0; index < Monitor.Panes.Count; index++)
        {
            SplitPaneViewModel pane = Monitor.Panes[index];
            if (Monitor.Orientation == SplitOrientation.Horizontal)
            {
                Surface.ColumnDefinitions[index * 2].Width = new GridLength(pane.StarExtent, GridUnitType.Star);
            }
            else
            {
                Surface.RowDefinitions[index * 2].Height = new GridLength(pane.StarExtent, GridUnitType.Star);
            }

            if (_extentLabels.TryGetValue(pane.RoleId, out TextBlock? label))
            {
                label.Text = pane.ExtentPercentage;
            }
        }
    }

    private void EnsureDividerThicknessIsValid()
    {
        if (!double.IsFinite(DividerThickness) || DividerThickness <= 0D)
        {
            throw new InvalidOperationException("DividerThickness must be finite and positive.");
        }
    }

    private void EndDrag()
    {
        _dragPointerId = null;
        _dragDividerIndex = -1;
        _previousPointerPosition = 0D;
    }
}
