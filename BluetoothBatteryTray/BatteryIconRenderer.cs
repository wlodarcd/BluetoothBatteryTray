using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace BluetoothBatteryTray;

/// <summary>
/// Renders tray icons: a glyph for the device type with a color-coded battery bar underneath.
/// </summary>
internal static class BatteryIconRenderer
{
    // Drawn at 32px so the icon stays sharp on high-DPI displays; Windows scales it down.
    private const int Size = 32;

    private static readonly Color Good = Color.FromArgb(46, 190, 80);
    private static readonly Color Medium = Color.FromArgb(245, 175, 0);
    private static readonly Color Low = Color.FromArgb(235, 65, 55);

    public static Color GetColor(int percentage) => percentage switch
    {
        > 50 => Good,
        > 20 => Medium,
        _ => Low,
    };

    /// <summary>True when the Windows taskbar uses the light theme (dark glyphs needed).</summary>
    public static bool IsLightTaskbar()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is 1;
    }

    /// <summary>
    /// Creates an icon the caller owns and must dispose. Pass <c>null</c> for an unknown level.
    /// </summary>
    public static Icon Render(int? percentage, DeviceKind kind, bool lightTaskbar)
    {
        using var bitmap = new Bitmap(Size, Size);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            var foreground = lightTaskbar ? Color.FromArgb(32, 32, 32) : Color.White;
            DrawGlyph(graphics, kind, foreground);
            DrawBatteryBar(graphics, percentage, foreground);
        }

        return IconFromBitmap(bitmap);
    }

    private static void DrawBatteryBar(Graphics graphics, int? percentage, Color foreground)
    {
        var track = new Rectangle(1, 25, Size - 2, 6);
        using (var trackBrush = new SolidBrush(Color.FromArgb(lightTrackAlpha(foreground), foreground)))
        using (var trackPath = RoundedRectangle(track, 3))
        {
            graphics.FillPath(trackBrush, trackPath);
        }

        if (percentage is not { } level)
        {
            return;
        }

        var fillWidth = Math.Max(4, (int)Math.Round(track.Width * level / 100.0));
        using var fillBrush = new SolidBrush(GetColor(level));
        using var fillPath = RoundedRectangle(new Rectangle(track.X, track.Y, fillWidth, track.Height), 3);
        graphics.FillPath(fillBrush, fillPath);

        static int lightTrackAlpha(Color color) => color.R > 128 ? 90 : 70;
    }

    private static void DrawGlyph(Graphics graphics, DeviceKind kind, Color foreground)
    {
        using var brush = new SolidBrush(foreground);
        using var pen = new Pen(foreground, 3f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };

        switch (kind)
        {
            case DeviceKind.Headphones:
                graphics.DrawArc(pen, 6, 3, 20, 20, 180, 180);
                FillRounded(graphics, brush, new Rectangle(3, 12, 7, 11), 3);
                FillRounded(graphics, brush, new Rectangle(22, 12, 7, 11), 3);
                break;

            case DeviceKind.Mouse:
                FillRounded(graphics, brush, new Rectangle(9, 1, 14, 22), 7);
                Cut(graphics, g =>
                {
                    using var cutPen = new Pen(Color.Transparent, 1.6f);
                    g.DrawLine(cutPen, 16, 1, 16, 10);
                    g.DrawLine(cutPen, 9, 10, 23, 10);
                });
                break;

            case DeviceKind.Keyboard:
                FillRounded(graphics, brush, new Rectangle(1, 4, 30, 18), 3);
                Cut(graphics, g =>
                {
                    using var cutBrush = new SolidBrush(Color.Transparent);
                    for (var i = 0; i < 6; i++)
                    {
                        g.FillRectangle(cutBrush, 4 + (i * 4.4f), 7, 2.6f, 3f);
                    }

                    for (var i = 0; i < 5; i++)
                    {
                        g.FillRectangle(cutBrush, 6 + (i * 4.6f), 12, 2.6f, 3f);
                    }

                    g.FillRectangle(cutBrush, 9, 17, 14, 2.6f);
                });
                break;

            default:
                // Bluetooth rune.
                graphics.DrawLines(pen,
                [
                    new PointF(9, 7), new PointF(23, 17.5f), new PointF(16, 23),
                    new PointF(16, 1), new PointF(23, 6.5f), new PointF(9, 17),
                ]);
                break;
        }

        // Punches transparent holes into what has been drawn so far.
        void Cut(Graphics g, Action<Graphics> draw)
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            draw(g);
            g.CompositingMode = CompositingMode.SourceOver;
        }
    }

    private static void FillRounded(Graphics graphics, Brush brush, Rectangle bounds, int radius)
    {
        using var path = RoundedRectangle(bounds, radius);
        graphics.FillPath(brush, path);
    }

    private static Icon IconFromBitmap(Bitmap bitmap)
    {
        var handle = bitmap.GetHicon();
        try
        {
            // Clone so the managed Icon owns its data and the native handle can be freed.
            using var temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        var path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}
