namespace Scena.Layouts.Model;

public readonly record struct NormalizedBounds
{
    public NormalizedBounds(double x, double y, double width, double height)
    {
        EnsureUnitInterval(x, nameof(x));
        EnsureUnitInterval(y, nameof(y));
        EnsureUnitInterval(width, nameof(width));
        EnsureUnitInterval(height, nameof(height));

        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Width and height must be greater than zero.");
        }

        if (x + width > 1 || y + height > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Bounds must remain inside the normalized monitor area.");
        }

        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public double X { get; }

    public double Y { get; }

    public double Width { get; }

    public double Height { get; }

    private static void EnsureUnitInterval(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(parameterName, "The value must be between zero and one.");
        }
    }
}

