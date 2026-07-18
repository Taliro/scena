namespace Scena.Desktop.Discovery.Monitors;

public sealed record ObservedMonitorViewModel(
    string Id,
    string DeviceName,
    string DisplayName,
    bool IsPrimary,
    int Ordinal);
