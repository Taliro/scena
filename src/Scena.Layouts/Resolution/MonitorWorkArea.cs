using Scena.Layouts.Model;

namespace Scena.Layouts.Resolution;

public readonly record struct MonitorWorkArea(MonitorSlot Slot, int X, int Y, int Width, int Height)
{
    public MonitorWorkArea Validate()
    {
        if (Width <= 0 || Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Width), "Monitor dimensions must be greater than zero.");
        }

        return this;
    }
}

