using System.ComponentModel;
using System.Runtime.InteropServices;
using Scena.Desktop.Tray.Interop;

namespace Scena.Desktop.Tray.Icon;

public sealed class ScenaIconFactory : IScenaIconFactory
{
    private const int SamplesPerAxis = 4;

    public ScenaIcon Create(int pixelSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pixelSize, 16);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pixelSize, 256);

        TrayNativeMethods.BitmapInfo bitmapInfo = TrayNativeMethods.BitmapInfo.Create(pixelSize);
        nint colorBitmap = TrayNativeMethods.CreateDibSection(0, ref bitmapInfo, 0, out nint pixelBuffer, 0, 0);
        if (colorBitmap == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Scena could not render its icon.");
        }

        nint maskBitmap = 0;
        try
        {
            Marshal.Copy(Rasterize(pixelSize), 0, pixelBuffer, pixelSize * pixelSize * 4);
            maskBitmap = TrayNativeMethods.CreateBitmap(pixelSize, pixelSize, 1, 1, 0);
            if (maskBitmap == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Scena could not render its icon mask.");
            }

            TrayNativeMethods.IconInfo iconInfo = new()
            {
                IsIcon = true,
                ColorBitmap = colorBitmap,
                MaskBitmap = maskBitmap,
            };
            nint iconHandle = TrayNativeMethods.CreateIconIndirect(ref iconInfo);
            return iconHandle != 0
                ? new ScenaIcon(iconHandle)
                : throw new Win32Exception(Marshal.GetLastWin32Error(), "Scena could not create its icon.");
        }
        finally
        {
            if (maskBitmap != 0)
            {
                TrayNativeMethods.DeleteObject(maskBitmap);
            }

            TrayNativeMethods.DeleteObject(colorBitmap);
        }
    }

    private static byte[] Rasterize(int size)
    {
        byte[] pixels = new byte[size * size * 4];
        int sampleCount = SamplesPerAxis * SamplesPerAxis;

        for (int pixelY = 0; pixelY < size; pixelY++)
        {
            for (int pixelX = 0; pixelX < size; pixelX++)
            {
                double red = 0;
                double green = 0;
                double blue = 0;
                int coveredSamples = 0;

                for (int sampleY = 0; sampleY < SamplesPerAxis; sampleY++)
                {
                    for (int sampleX = 0; sampleX < SamplesPerAxis; sampleX++)
                    {
                        double x = (pixelX + (sampleX + 0.5) / SamplesPerAxis) / size;
                        double y = (pixelY + (sampleY + 0.5) / SamplesPerAxis) / size;
                        if (!InsideRoundedRectangle(x, y, 0.04, 0.04, 0.96, 0.96, 0.24))
                        {
                            continue;
                        }

                        coveredSamples++;
                        if (InsideScenaMark(x, y))
                        {
                            red += 248;
                            green += 250;
                            blue += 255;
                        }
                        else
                        {
                            double gradient = (x + y) / 2;
                            red += Mix(103, 24, gradient);
                            green += Mix(80, 184, gradient);
                            blue += Mix(243, 201, gradient);
                        }
                    }
                }

                if (coveredSamples == 0)
                {
                    continue;
                }

                int offset = (pixelY * size + pixelX) * 4;
                pixels[offset] = (byte)Math.Round(blue / coveredSamples);
                pixels[offset + 1] = (byte)Math.Round(green / coveredSamples);
                pixels[offset + 2] = (byte)Math.Round(red / coveredSamples);
                pixels[offset + 3] = (byte)Math.Round(255d * coveredSamples / sampleCount);
            }
        }

        return pixels;
    }

    private static bool InsideScenaMark(double x, double y) =>
        InsideRoundedRectangle(x, y, 0.25, 0.22, 0.75, 0.35, 0.065) ||
        InsideRoundedRectangle(x, y, 0.22, 0.28, 0.36, 0.52, 0.07) ||
        InsideRoundedRectangle(x, y, 0.27, 0.44, 0.73, 0.57, 0.065) ||
        InsideRoundedRectangle(x, y, 0.64, 0.49, 0.78, 0.72, 0.07) ||
        InsideRoundedRectangle(x, y, 0.25, 0.65, 0.75, 0.78, 0.065);

    private static bool InsideRoundedRectangle(
        double x,
        double y,
        double left,
        double top,
        double right,
        double bottom,
        double radius)
    {
        double centerX = (left + right) / 2;
        double centerY = (top + bottom) / 2;
        double halfWidth = (right - left) / 2;
        double halfHeight = (bottom - top) / 2;
        double effectiveRadius = Math.Min(radius, Math.Min(halfWidth, halfHeight));
        double innerHalfWidth = Math.Max(0, halfWidth - effectiveRadius);
        double innerHalfHeight = Math.Max(0, halfHeight - effectiveRadius);
        double nearestX = Math.Clamp(x, centerX - innerHalfWidth, centerX + innerHalfWidth);
        double nearestY = Math.Clamp(y, centerY - innerHalfHeight, centerY + innerHalfHeight);
        double deltaX = x - nearestX;
        double deltaY = y - nearestY;
        return deltaX * deltaX + deltaY * deltaY <= effectiveRadius * effectiveRadius;
    }

    private static double Mix(double start, double end, double amount) => start + ((end - start) * amount);
}
