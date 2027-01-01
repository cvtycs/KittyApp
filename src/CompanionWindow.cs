using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32.SafeHandles;

namespace BowCursor
{
    // All overlays are our own top-level windows. No handles to other apps
    // are used for anything except identifying the foreground and reading bounds.
    internal sealed partial class Companion : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds
        {
            public int Left, Top, Right, Bottom;
            public Rect Rect => new Rect(Left, Top, Math.Max(0, Right - Left), Math.Max(0, Bottom - Top));
        }
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo { public int Size; public Bounds Monitor, Work; public uint Flags; }
        delegate bool ChildCallback(IntPtr child, IntPtr param);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] static extern IntPtr BeginDeferWindowPos(int count);
        [DllImport("user32.dll")] static extern IntPtr DeferWindowPos(IntPtr batch, IntPtr hwnd,
            IntPtr after, int x, int y, int width, int height, int flags);
        [DllImport("user32.dll")] static extern bool EndDeferWindowPos(IntPtr batch);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder name, int count);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr hwnd, ChildCallback callback, IntPtr param);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Bounds bounds, int cb);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int SetWindowLong(IntPtr hwnd, int index, int value);

        [DllImport("kernel32.dll")]
        static extern SafeProcessHandle OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(SafeProcessHandle process, int flags,
            StringBuilder name, ref int length);

        // Process.GetProcessById on .NET Framework can build a system-wide
        // snapshot. Query only the owner of the window being classified.
        internal static string ProcessName(int pid)
        {
            if (pid <= 0) return "";
            const int queryLimitedInformation = 0x1000;
            using (var process = OpenProcess(queryLimitedInformation, false, pid))
            {
                if (!process.IsInvalid)
                {
                    var path = new StringBuilder(512);
                    int count = path.Capacity;
                    if (QueryFullProcessImageName(process, 0, path, ref count))
                        return Path.GetFileNameWithoutExtension(path.ToString());
                }
            }
            // Protected apps and unusually long paths may have only a name.
            try { using (var app = Process.GetProcessById(pid)) return app.ProcessName; }
            catch (Exception e) when (e is ArgumentException || e is Win32Exception || e is InvalidOperationException) { return ""; }
        }

        static Decorations Identify(string name)
        {
            if (name.Equals("StartMenuExperienceHost", StringComparison.OrdinalIgnoreCase)) return Decorations.StartIcons;
            if (name.Equals("SystemSettings", StringComparison.OrdinalIgnoreCase)) return Decorations.Settings;
            if (name.Equals("WinStore.App", StringComparison.OrdinalIgnoreCase)) return Decorations.Store;
            return Decorations.None;
        }

        static Decorations Identify(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return Decorations.None;
            var name = new StringBuilder(128);
            GetClassName(hwnd, name, name.Capacity);
            GetWindowThreadProcessId(hwnd, out int pid);
            var app = ProcessName(pid);
            if (name.ToString() == "CabinetWClass" && app.Equals("explorer", StringComparison.OrdinalIgnoreCase))
                return Decorations.Explorer;
            if (!app.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase) ||
                name.ToString() != "ApplicationFrameWindow") return Identify(app);
            var found = Decorations.None;
            EnumChildWindows(hwnd, (child, _) =>
            {
                GetWindowThreadProcessId(child, out int inner);
                if (inner != pid) found = Identify(ProcessName(inner));
                return found == Decorations.None;
            }, IntPtr.Zero);
            return found;
        }

        // Explorer's own modal dialog can temporarily own the foreground.
        // Keep the frame on its parent, never on a dialog or a different app.
        static IntPtr DecoratedOwner(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return hwnd;
            var name = new StringBuilder(64);
            GetClassName(hwnd, name, name.Capacity);
            if (name.ToString() != "#32770") return hwnd;
            const uint rootOwner = 3;
            var parent = GetAncestor(hwnd, rootOwner);
            if (parent == hwnd || parent == IntPtr.Zero || !IsWindowVisible(parent)) return hwnd;
            GetWindowThreadProcessId(hwnd, out int childProcess);
            GetWindowThreadProcessId(parent, out int ownerProcess);
            return ownerProcess == childProcess && Identify(parent) == Decorations.Explorer ? parent : hwnd;
        }

        internal enum FrameStatus { Hidden, Pending, Ready }

        static FrameStatus ReadFrame(IntPtr hwnd, out Rect frame, out Rect work, out double scale)
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            frame = work = Rect.Empty;
            scale = 1;
            if (IsIconic(hwnd) || !IsWindowVisible(hwnd)) return FrameStatus.Hidden;
            if (!GetMonitorInfo(MonitorFromWindow(hwnd, 2), ref info) ||
                DwmGetWindowAttribute(hwnd, 9, out Bounds bounds, Marshal.SizeOf(typeof(Bounds))) != 0 ||
                bounds.Right <= bounds.Left || bounds.Bottom <= bounds.Top) return FrameStatus.Pending;
            try { scale = Math.Max(1, GetDpiForWindow(hwnd) / 96d); }
            catch (EntryPointNotFoundException) { } // Windows 10 before 1607
            work = info.Work.Rect;
            frame = Rect.Intersect(bounds.Rect, work);
            return frame.Width >= 220 * scale && frame.Height >= 170 * scale ? FrameStatus.Ready : FrameStatus.Hidden;
        }

        // All rectangles use physical screen coordinates, including negative
        // coordinates on a monitor to the left of the primary display.
        internal static Rect[] Edges(Rect frame, double scale)
        {
            var edges = new Rect[4];
            ArrangeEdges(frame, scale, edges);
            return edges;
        }

        static void ArrangeEdges(Rect frame, double scale, Rect[] edges)
        {
            double band = Math.Ceiling(22 * scale), stroke = Math.Ceiling(3 * scale);
            edges[0] = new Rect(frame.Left, frame.Top, frame.Width, band);
            edges[1] = new Rect(frame.Left, frame.Bottom - band, frame.Width, band);
            edges[2] = new Rect(frame.Left, frame.Top + band, stroke, frame.Height - band * 2);
            edges[3] = new Rect(frame.Right - stroke, frame.Top + band, stroke, frame.Height - band * 2);
        }

        internal static Rect Place(Rect frame, Rect work, double scale, int corner, bool menu)
        {
            double w = Math.Ceiling((menu ? 228 : 62) * scale), h = Math.Ceiling((menu ? 270 : 58) * scale);
            bool right = corner == 0 || corner == 3;
            bool bottom = corner <= 1;
            // Ease the badge inside the frame as space runs out. Switching
            // sides in one step used to jump by an entire badge width.
            double margin = 3 * scale;
            double gap = right ? work.Right - frame.Right : frame.Left - work.Left;
            double inset = Math.Max(0, 1 - gap / (w + margin)) * (right ? 20 : 12) * scale;
            double offset = Math.Min(margin, gap - w) - inset;
            double x = right ? frame.Right + offset : frame.Left - w - offset;
            double y = bottom ? frame.Bottom - h - 26 * scale : frame.Top + 85 * scale;
            y = Math.Max(frame.Top + 52 * scale, y);
            x = Math.Max(work.Left, Math.Min(work.Right - w, x));
            y = Math.Max(work.Top, Math.Min(work.Bottom - h, y));
            // Round half pixels in a consistent direction at 125%/150% DPI.
            // Rounding to even alternates between a zero and a two-pixel step.
            return new Rect(Math.Floor(x + .5), Math.Floor(y + .5), w, h);
        }

        internal static void Configure(Window window, bool passive)
        {
            window.WindowStyle = WindowStyle.None;
            window.AllowsTransparency = true;
            window.Background = Brushes.Transparent;
            window.ResizeMode = ResizeMode.NoResize;
            window.ShowActivated = window.ShowInTaskbar = window.Focusable = false;
            window.Width = window.Height = 1;
            window.Topmost = true;
            window.SourceInitialized += (_, __) =>
            {
                const int extended = -20, noActivate = 0x08000000, toolWindow = 0x80, transparent = 0x20;
                var handle = new WindowInteropHelper(window).Handle;
                // AllowsTransparency creates a layered window. WS_EX_TRANSPARENT
                // then passes all pointer input through the decorative frame.
                int flags = noActivate | toolWindow | (passive ? transparent : 0);
                SetWindowLong(handle, extended, GetWindowLong(handle, extended) | flags);
                if ((GetWindowLong(handle, extended) & flags) != flags)
                    throw new InvalidOperationException(Strings.CompanionInput);
            };
        }

        // Position all four strips and the badge together. A move without
        // a resize reuses the already rendered layered window surfaces.
        internal static bool PositionBatch(IntPtr[] handles, Rect[] next, Rect[] last)
        {
            const int noSize = 1, noZOrder = 4, noActivate = 16;
            IntPtr batch = BeginDeferWindowPos(handles.Length);
            if (batch == IntPtr.Zero) return false;
            for (int i = 0; i < handles.Length; i++)
            {
                var rect = next[i];
                if (rect == last[i]) continue;
                int flags = noActivate | noZOrder | (rect.Size == last[i].Size ? noSize : 0);
                batch = DeferWindowPos(batch, handles[i], IntPtr.Zero, (int)rect.Left, (int)rect.Top,
                    (int)rect.Width, (int)rect.Height, flags);
                if (batch == IntPtr.Zero) return false;
            }
            return EndDeferWindowPos(batch);
        }

        internal static void MoveOverlay(Window window, Rect target)
        {
            var handle = new WindowInteropHelper(window).EnsureHandle();
            const int noZOrder = 4, noActivate = 16;
            if (!SetWindowPos(handle, IntPtr.Zero, (int)target.X, (int)target.Y, (int)target.Width,
                (int)target.Height, noActivate | noZOrder)) throw new Win32Exception();
            if (!window.IsVisible) window.Show();
        }
    }
}
