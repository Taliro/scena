using Scena.Layouts.Model;

namespace Scena.Desktop.Stage;

public sealed class WindowTileViewModel(
    string displayName,
    string caption,
    string glyph,
    bool isIntervention,
    NormalizedBounds bounds)
{
    public string DisplayName { get; } = displayName;

    public string Caption { get; } = caption;

    public string Glyph { get; } = glyph;

    public bool IsIntervention { get; } = isIntervention;

    public NormalizedBounds Bounds { get; } = bounds;
}

