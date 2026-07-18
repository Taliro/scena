using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Scena.Desktop.Themes;

public static class LiquidGlassBrushes
{
    public static Brush Card => Get("ScenaGlassCardBrush");

    public static Brush CardStrong => Get("ScenaGlassCardStrongBrush");

    public static Brush Button => Get("ScenaButtonSurfaceBrush");

    public static Brush PlacementTile => Get("ScenaPlacementTileBrush");

    public static Brush Stroke => Get("ScenaGlassStrokeBrush");

    public static Brush StrokeStrong => Get("ScenaGlassStrokeStrongBrush");

    public static Brush SecondaryText => Get("TextFillColorSecondaryBrush");

    private static Brush Get(string key) =>
        Application.Current.Resources[key] as Brush
        ?? throw new InvalidOperationException($"La ressource de thème '{key}' est indisponible.");
}
