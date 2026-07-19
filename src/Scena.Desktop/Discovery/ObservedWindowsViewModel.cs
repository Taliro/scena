using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Scena.AgentControl.Client;
using Scena.AgentControl.Session;
using Scena.AgentControl.Snapshots;
using Scena.Desktop.Discovery.Monitors;
using Scena.Desktop.Localization;

namespace Scena.Desktop.Discovery;

public sealed class ObservedWindowsViewModel : ObservableObject, IObservedWindowSource, IObservedMonitorSource
{
    private readonly IAgentSession _agentSession;
    private readonly IDesktopSnapshotReader _snapshotReader;
    private readonly IWindowActivator _windowActivator;
    private readonly IObservedWindowMapper _mapper;
    private readonly IMonitorPresentationMapper _monitorMapper;
    private readonly ITextLocalizer _text;
    private readonly ObservableCollection<ObservedMonitorViewModel> _monitors = [];
    private string _summary;
    private string? _errorMessage;
    private bool _connected;

    public ObservedWindowsViewModel(
        IAgentSession agentSession,
        IDesktopSnapshotReader snapshotReader,
        IWindowActivator windowActivator,
        IObservedWindowMapper mapper,
        IMonitorPresentationMapper monitorMapper,
        ITextLocalizer text)
    {
        _agentSession = agentSession;
        _snapshotReader = snapshotReader;
        _windowActivator = windowActivator;
        _mapper = mapper;
        _monitorMapper = monitorMapper;
        _text = text;
        _summary = text.Format("WindowCountFormat", 0);
        Monitors = new ReadOnlyObservableCollection<ObservedMonitorViewModel>(_monitors);
    }

    public event EventHandler? WindowActivated;

    public ObservableCollection<ObservedWindowViewModel> Windows { get; } = [];

    public IReadOnlyList<ObservedWindowViewModel> AvailableWindows => Windows;

    public ReadOnlyObservableCollection<ObservedMonitorViewModel> Monitors { get; }

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await RefreshAsync(cancellationToken);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (!_connected)
        {
            AgentConnectionStatus status = await _agentSession.ConnectAsync(cancellationToken);
            _connected = status.State == AgentConnectionState.Ready;
            if (!_connected)
            {
                Windows.Clear();
                _monitors.Clear();
                Summary = _text["AgentUnavailable"];
                return;
            }
        }

        try
        {
            DesktopSnapshot snapshot = await _snapshotReader.GetSnapshotAsync(cancellationToken);
            Replace(
                Windows,
                snapshot.Windows
                    .Where(window => window.IsVisible)
                    .Select(window => _mapper.Map(window, ActivateAsync)));
            Replace(_monitors, _monitorMapper.Map(snapshot.Monitors));
            Summary = _text.Format("WindowCountFormat", Windows.Count);
            ErrorMessage = null;
        }
        catch (AgentClientException error)
        {
            Windows.Clear();
            _monitors.Clear();
            _connected = false;
            Summary = _text["WindowsUnavailable"];
            ErrorMessage = error.Message;
        }
    }

    private async Task ActivateAsync(string handle)
    {
        try
        {
            await _windowActivator.ActivateWindowAsync(handle);
            ErrorMessage = null;
            WindowActivated?.Invoke(this, EventArgs.Empty);
        }
        catch (AgentClientException error)
        {
            ErrorMessage = error.Message;
        }
    }

    private static void Replace<T>(ObservableCollection<T> destination, IEnumerable<T> source)
    {
        destination.Clear();
        foreach (T item in source)
        {
            destination.Add(item);
        }
    }
}
