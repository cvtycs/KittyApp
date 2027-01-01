using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace BowCursor
{
    // Transparent glyphs need an opaque center on top of a running app's
    // own logo. Only the opt-in taskbar layer uses this, never .ico exports.
    internal static class TaskbarBackdrop
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Pixel { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window, IntPtr dc);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Pixel point);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window, out Bounds bounds);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);
        [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc, int x, int y);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int width, int height);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] static extern int ExcludeClipRect(IntPtr dc, int left, int top, int right, int bottom);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dest, int x, int y, int width, int height,
            IntPtr source, int sourceX, int sourceY, uint operation);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);

        static bool Current(IntPtr tray, Rect bar)
        {
            if (tray == IntPtr.Zero || !GetWindowRect(tray, out var r) ||
                r.Left != bar.Left || r.Top != bar.Top || r.Right != bar.Right || r.Bottom != bar.Bottom)
                return false;
            var name = new StringBuilder(64);
            GetClassName(tray, name, name.Capacity);
            return name.ToString() == "Shell_TrayWnd" || name.ToString() == "Shell_SecondaryTrayWnd";
        }

        // Stay in the button's own gutter. Reading through the transparent
        // overlay here also picks up the taskbar tint and active highlight.
        internal static Pixel Gutter(Rect bar, double scale, Rect icon) => new Pixel
        {
            X = (int)Math.Round(bar.Left + (icon.Left - 2) * scale),
            Y = (int)Math.Round(bar.Top + (icon.Top + icon.Height / 2) * scale)
        };

        static Color DefaultColor()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    if (Equals(key?.GetValue("SystemUsesLightTheme"), 1))
                        return Color.FromRgb(235, 235, 235);
            }
            catch (Exception ex) when (Companion.Transient(ex)) { }
            return Color.FromRgb(48, 48, 48);
        }

        internal static bool Close(Color a, Color b) => a.A == b.A &&
            Math.Abs(a.R - b.R) <= 3 && Math.Abs(a.G - b.G) <= 3 && Math.Abs(a.B - b.B) <= 3;

        // A screen GetPixel can synchronize the whole display. Copy one
        // scanline per row into a temporary DC instead, clipping out every
        // pixel except the requested gutters before the single transfer.
        internal static void ReadRow(IntPtr screen, int y, (int X, int Index)[] points, Color[] colors)
        {
            if (screen == IntPtr.Zero || points.Length == 0) return;
            int left = points[0].X, width = points[points.Length - 1].X - left + 1;
            if (width <= 0 || width > 32768) return;
            IntPtr dc = IntPtr.Zero, bitmap = IntPtr.Zero, previous = IntPtr.Zero;
            try
            {
                if (width > 1)
                {
                    dc = CreateCompatibleDC(screen);
                    if (dc == IntPtr.Zero) return;
                    bitmap = CreateCompatibleBitmap(screen, width, 1);
                    if (bitmap == IntPtr.Zero) return;
                    previous = SelectObject(dc, bitmap);
                    if (previous == IntPtr.Zero) return;
                    for (int i = 1; i < points.Length; ++i)
                    {
                        int begin = points[i - 1].X - left + 1, end = points[i].X - left;
                        if (begin < end && ExcludeClipRect(dc, begin, 0, end, 1) == 0) return;
                    }
                    const uint copy = 0x00CC0020;
                    if (!BitBlt(dc, 0, 0, width, 1, screen, left, y, copy)) return;
                }
                foreach (var point in points)
                {
                    uint value = width == 1 ? GetPixel(screen, left, y) : GetPixel(dc, point.X - left, 0);
                    if (value != uint.MaxValue)
                        colors[point.Index] = Color.FromRgb((byte)value, (byte)(value >> 8), (byte)(value >> 16));
                }
            }
            finally
            {
                if (previous != IntPtr.Zero) SelectObject(dc, previous);
                if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
                if (dc != IntPtr.Zero) DeleteDC(dc);
            }
        }

        // Worker thread only. Skip occluded buttons and never persist samples.
        internal static Color[] Read(IntPtr tray, Rect bar, double scale,
            (Rect Icon, string Role)[] slots, Color[] previous)
        {
            var colors = new Color[slots.Length];
            if (Current(tray, bar))
            {
                var points = new List<(Pixel Point, int Index)>();
                for (int i = 0; i < slots.Length; ++i)
                {
                    if (slots[i].Role == null) continue;
                    var point = Gutter(bar, scale, slots[i].Icon);
                    const int root = 2;
                    if (point.X >= bar.Left && point.X < bar.Right && point.Y >= bar.Top &&
                        point.Y < bar.Bottom && GetAncestor(WindowFromPoint(point), root) == tray)
                        points.Add((point, i));
                }
                var dc = points.Count > 0 ? GetDC(IntPtr.Zero) : IntPtr.Zero;
                if (dc != IntPtr.Zero)
                {
                    try
                    {
                        foreach (var row in points.GroupBy(p => p.Point.Y))
                            ReadRow(dc, row.Key, row.Select(p => (p.Point.X, p.Index)).OrderBy(p => p.X).ToArray(), colors);
                    }
                    finally { ReleaseDC(IntPtr.Zero, dc); }
                }
            }

            Color? fallback = null;
            for (int i = 0; i < slots.Length; ++i)
            {
                if (slots[i].Role == null) continue;
                var old = previous != null && previous.Length == slots.Length ? previous[i] : default;
                if (colors[i].A == 255)
                {
                    // Ignore dither on translucent taskbars.
                    if (Close(colors[i], old)) colors[i] = old;
                }
                else if (old.A == 255) colors[i] = old;
                else
                {
                    if (!fallback.HasValue) fallback = DefaultColor();
                    colors[i] = fallback.Value;
                }
            }
            return colors;
        }

        // A highlight change only redraws the flat button centers. Keep
        // the cached glyphs and taskbar artwork on their existing layers.
        internal static DrawingImage Picture(Palette palette, double width, double height, double offset,
            (Rect Icon, string Role)[] slots, Color[] colors) =>
            Ink.Picture(palette, width, height, ink =>
            {
                for (int i = 0; i < slots.Length; ++i)
                {
                    if (slots[i].Role == null) continue;
                    var box = slots[i].Icon;
                    box.Offset(0, offset);
                    Cover(ink.Dc, box, colors[i]);
                }
            });

        static void Cover(DrawingContext dc, Rect icon, Color color)
        {
            // Leave room for badges, hover edges and the running indicator.
            // Cover the native 24-DIP square, including square-cornered icons.
            double inset = Math.Max(0, Math.Min(.5, (icon.Width - 26) / 2));
            Rect center = Rect.Inflate(icon, -inset, -inset);
            var brush = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
            brush.Freeze();
            dc.DrawRoundedRectangle(brush, null, center, 1.5, 1.5);
        }
    }
}
