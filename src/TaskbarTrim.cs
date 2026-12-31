using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace BowCursor
{
    // One non-activating, click-through layered window per visible taskbar.
    // Explorer's windows, settings, and z-order are never modified.
    internal sealed class TaskbarTrim : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds
        {
            public int Left, Top, Right, Bottom;
            public Rect Rect => new Rect(Left, Top, Math.Max(0, Right - Left), Math.Max(0, Bottom - Top));
        }
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo { public int Size; public Bounds Monitor, Work; public uint Flags; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr previous, string name, string title);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Bounds bounds);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder name, int count);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Bounds bounds, int cb);

        static Rect Front()
        {
            var hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd)) return Rect.Empty;
            var name = new StringBuilder(128);
            GetClassName(hwnd, name, name.Capacity);
            if (name.ToString() == "Progman" || name.ToString() == "WorkerW") return Rect.Empty;
            if (DwmGetWindowAttribute(hwnd, 9, out Bounds b, Marshal.SizeOf(typeof(Bounds))) != 0 &&
                !GetWindowRect(hwnd, out b)) return Rect.Empty;
            return b.Rect;
        }

        // An auto-hidden bar reserves none (or only a couple pixels) of the
        // monitor's work area, even while the user is hovering over it.
        internal static bool Visible(Rect bar, Rect monitor, Rect work, Rect foreground)
        {
            if (bar.IsEmpty || Math.Min(bar.Width, bar.Height) < 20 || !monitor.Contains(bar)) return false;
            if (!foreground.IsEmpty && foreground.Contains(monitor)) return false;
            return bar.Bottom <= work.Top + 2 || bar.Top >= work.Bottom - 2 ||
                bar.Right <= work.Left + 2 || bar.Left >= work.Right - 2;
        }

        // Ask only for physical control bounds, never titles or names. A slow
        // shell provider cannot block the UI thread, and no UIA object crosses it.
        static Rect[] Buttons(IntPtr taskbar)
        {
            try
            {
                var root = AutomationElement.FromHandle(taskbar);
                var request = new CacheRequest { AutomationElementMode = AutomationElementMode.None };
                request.Add(AutomationElement.BoundingRectangleProperty);
                var controls = new[] { ControlType.Button, ControlType.SplitButton, ControlType.ListItem,
                    ControlType.TabItem, ControlType.CheckBox, ControlType.RadioButton, ControlType.Edit,
                    ControlType.Text, ControlType.MenuItem, ControlType.ComboBox, ControlType.Hyperlink };
                var filter = new OrCondition(controls.Select(c => (System.Windows.Automation.Condition)new PropertyCondition(
                    AutomationElement.ControlTypeProperty, c)).ToArray());
                using (request.Activate())
                {
                    return root.FindAll(TreeScope.Descendants, filter).Cast<AutomationElement>()
                        .Select(e => e.Cached.BoundingRectangle).Where(r => !r.IsEmpty && r.Width > 0 && r.Height > 0).ToArray();
                }
            }
            catch (Exception) { return Array.Empty<Rect>(); } // Tray restart or unavailable UI Automation provider.
        }

        // Return a safe horizontal interval in logical pixels between controls.
        // Leave extra space for hover animations, widgets, clock, and tray.
        internal static Rect Gap(Rect bar, double scale, Rect[] buttons)
        {
            if (bar.Height >= bar.Width || buttons == null) return Rect.Empty;
            var occupied = buttons.Where(b => b.IntersectsWith(bar)).OrderBy(b => b.Left).ToArray();
            if (occupied.Length < 2 || !occupied.Any(b => b.Left < bar.Right - 220 * scale &&
                b.Right > bar.Left + 92 * scale)) return Rect.Empty;
            double cursor = 92, end = bar.Width / scale - 220, start = 0, length = 0;
            void Consider(double right)
            {
                if (right - cursor > length) { start = cursor; length = right - cursor; }
            }
            foreach (var b in occupied)
            {
                Consider(Math.Min((b.Left - bar.Left) / scale - 16, end));
                cursor = Math.Max(cursor, (b.Right - bar.Left) / scale + 16);
            }
            Consider(end);
            return length >= 84 ? new Rect(Math.Round(start), 0, Math.Floor(length), bar.Height / scale) : Rect.Empty;
        }

        public static DrawingImage Preview(Palette p, double width = 660, double height = 48, double freeWidth = 0)
            => Draw(p, width, height, new Rect(0, 0, freeWidth > 0 ? freeWidth : width, height));

        static DrawingImage Draw(Palette p, double width, double height, Rect space, bool top = false)
        {
            return Ink.Picture(p, width, height, ink =>
            {
                var dc = ink.Dc;
                dc.PushOpacity(.075);
                dc.DrawRectangle(p.Main, null, new Rect(0, 0, width, height));
                dc.Pop();
                if (top) dc.PushTransform(new MatrixTransform(1, 0, 0, -1, 0, height));
                // The center of a button stays clear. Along the edge a translucent
                // satin border fades to transparent within the first few pixels.
                var blush = Ink.Fade(p.Soft, p.Main, 90);
                blush.GradientStops[1].Color = Colors.Transparent;
                dc.PushOpacity(.43);
                dc.DrawRectangle(blush, null, new Rect(0, 0, width, Math.Min(11, height * .25)));
                dc.Pop();
                dc.PushOpacity(.88);
                dc.DrawRectangle(p.Main, null, new Rect(0, 0, width, 1));
                dc.Pop();
                double count = Math.Max(1, Math.Round(width / 18)), step = width / count;
                for (int i = 0; i < count; i++)
                {
                    double x = step * (i + .5);
                    bool clear = !space.IsEmpty && x > space.Left + 9 && x < space.Right - 9;
                    dc.PushOpacity(clear ? .97 : .55);
                    dc.PushTransform(new TranslateTransform(x, 0));
                    dc.PushTransform(new ScaleTransform(step / 18, (clear ? 1 : .53) * Math.Min(1, height / 40)));
                    ink.Path("M-9 0 C-8 9 8 9 9 0", p.Soft, Ink.White, .85);
                    ink.Path("M-9 0 Q0 9 9 0Z", p.Main);
                    ink.Oval(0, 3.6, 1.15, 1.15, Ink.White);
                    dc.Pop(); dc.Pop(); dc.Pop();
                }
                if (top) dc.Pop();
                if (space.IsEmpty) return;
                double center = space.Left + space.Width / 2;
                double size = Math.Min(42, height * .84);
                double y = height * (top ? .44 : .56);
                dc.PushOpacity(.19);
                dc.PushOpacityMask(new LinearGradientBrush(new GradientStopCollection {
                    new GradientStop(Colors.Transparent, 0), new GradientStop(Colors.White, .24),
                    new GradientStop(Colors.White, .76), new GradientStop(Colors.Transparent, 1)
                }, 0));
                dc.DrawRectangle(p.Soft, null, space);
                dc.Pop(); dc.Pop();
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int n = 0; n < 4; n++)
                    {
                        double offset = size * (.84 + .61 * n);
                        if (offset > space.Width / 2 - 9) break;
                        double x = center + side * offset;
                        if (n % 2 == 0) ink.Heart(x, y + size * .04, size * (n == 0 ? .31 : .21), side * 16,
                            n == 0 ? p.Main : p.Soft, Ink.White, 3.8);
                        else ink.Sparkle(x, y - size * .12, size * (n == 1 ? .23 : .16), -side * 8, Ink.Gold, Ink.White);
                    }
                }
                ink.Kitty(center, y, size, -5, true, true);
            });
        }

        sealed class Layer
        {
            public readonly Window Window = new Window();
            readonly Image image = new Image { IsHitTestVisible = false, Stretch = Stretch.Fill };
            Task<Rect[]> probe;
            DateTime nextProbe, freshUntil;
            Rect space = Rect.Empty, position = Rect.Empty;
            double dpi;
            int edge;
            Palette color;

            public Layer()
            {
                Companion.Configure(Window, true);
                Window.IsHitTestVisible = false;
                Window.Content = image;
            }

            public void Update(IntPtr tray, Rect bar, Rect work, double scale, Palette palette)
            {
                bool vertical = bar.Height > bar.Width;
                int orient = vertical ? (bar.Left >= work.Right - 2 ? 3 : 1) : (bar.Top >= work.Bottom - 2 ? 0 : 2);
                bool moved = position != bar || scale != dpi || orient != edge;
                var available = moved ? Rect.Empty : space;
                var now = DateTime.UtcNow;
                if (probe != null && probe.IsCompleted)
                {
                    if (!moved && !probe.IsFaulted) available = Gap(bar, scale, probe.Result);
                    probe = null;
                    freshUntil = now.AddSeconds(3);
                }
                if (now > freshUntil) available = Rect.Empty;
                if (!vertical && probe == null && (moved || now >= nextProbe))
                {
                    probe = Task.Run(() => Buttons(tray));
                    nextProbe = now.AddSeconds(1.5);
                }
                if (moved || color != palette || space != available)
                {
                    double width = (vertical ? bar.Height : bar.Width) / scale;
                    double height = (vertical ? bar.Width : bar.Height) / scale;
                    image.Source = Draw(palette, width, height, available, orient == 2);
                    image.LayoutTransform = vertical ? new RotateTransform(orient * 90) : Transform.Identity;
                    position = bar;
                    dpi = scale;
                    edge = orient;
                    space = available;
                    color = palette;
                }
                if (moved || !Window.IsVisible) Companion.MoveOverlay(Window, bar);
            }
        }

        readonly Dictionary<IntPtr, Layer> layers = new Dictionary<IntPtr, Layer>();
        bool closed;
        public void Update(Palette color)
        {
            if (closed) return;
            var seen = new HashSet<IntPtr>();
            if (color != null)
            {
                var foreground = Front();
                foreach (string name in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
                {
                    IntPtr hwnd = IntPtr.Zero;
                    while ((hwnd = FindWindowEx(IntPtr.Zero, hwnd, name, null)) != IntPtr.Zero)
                    {
                        var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                        if (!IsWindowVisible(hwnd) || !GetWindowRect(hwnd, out var bar) ||
                            !GetMonitorInfo(MonitorFromWindow(hwnd, 0), ref info)) continue;
                        var visibleBar = Rect.Intersect(bar.Rect, info.Monitor.Rect);
                        if (!Visible(visibleBar, info.Monitor.Rect, info.Work.Rect, foreground)) continue;
                        double scale = 1;
                        try { scale = Math.Max(1, GetDpiForWindow(hwnd) / 96d); }
                        catch (EntryPointNotFoundException) { }
                        if (!layers.TryGetValue(hwnd, out var layer)) layers[hwnd] = layer = new Layer();
                        layer.Update(hwnd, visibleBar, info.Work.Rect, scale, color);
                        seen.Add(hwnd);
                    }
                }
            }
            foreach (var handle in layers.Keys.Where(h => !seen.Contains(h)).ToArray())
            {
                layers[handle].Window.Close();
                layers.Remove(handle);
            }
        }

        public void Dispose()
        {
            if (!closed) Update(null);
            closed = true;
        }
    }
}
