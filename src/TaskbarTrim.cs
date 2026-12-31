using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;

namespace BowCursor
{
    // One non-activating, click-through layered window per visible taskbar.
    // Explorer's windows, settings, and z-order are never modified.
    internal sealed class TaskbarTrim : IDisposable
    {
        static readonly Stopwatch clock = Stopwatch.StartNew();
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
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, out int processId);
        [StructLayout(LayoutKind.Sequential)] struct CursorPoint { public int X, Y; }
        [DllImport("user32.dll")] static extern bool GetCursorPos(out CursorPoint point);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder name, int count);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Bounds bounds, int cb);

        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);

        // Start can put both the tray and its own transparent surface above us.
        // Traverse only our immediate predecessors, never reorder shell windows.
        internal static bool Covered(IntPtr trim, IntPtr tray, IntPtr shell, Func<IntPtr, uint, IntPtr> neighbor)
        {
            const uint previous = 3;
            var above = trim;
            for (int i = 0; i < 32; ++i)
            {
                above = neighbor(above, previous);
                if (above == IntPtr.Zero) break;
                if (above == tray || above == shell) return true;
            }
            return false;
        }

        // Identify the shell once per foreground transition, including when
        // its window is still animating and not yet the size of the monitor.
        static bool? IsShell(IntPtr hwnd, out bool menu)
        {
            menu = false;
            if (hwnd == IntPtr.Zero) return false;
            var name = new StringBuilder(128);
            GetClassName(hwnd, name, name.Capacity);
            switch (name.ToString())
            {
                case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": return true;
                case "CabinetWClass": return false; // Explorer can itself be fullscreen.
            }
            GetWindowThreadProcessId(hwnd, out int id);
            try
            {
                using (var app = Process.GetProcessById(id)) return menu = MenuHost(app.ProcessName);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException ||
                ex is System.ComponentModel.Win32Exception) { return null; }
        }

        static Rect Front(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd)) return Rect.Empty;
            if (DwmGetWindowAttribute(hwnd, 9, out Bounds b, Marshal.SizeOf(typeof(Bounds))) != 0 &&
                !GetWindowRect(hwnd, out b)) return Rect.Empty;
            return b.Rect;
        }

        static readonly HashSet<string> shellHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "StartMenuExperienceHost", "SearchHost", "SearchApp", "SearchUI", "ShellExperienceHost", "ShellHost" };
        internal static bool MenuHost(string process) => shellHosts.Contains(process);

        // A shell flyout can cover the entire tray even when GetWindow
        // reports no window above the trim. Keep a transparent, click-through
        // margin on the desktop side. No HWND move on open/close.
        internal static Rect SurfaceBounds(Rect bar, double scale, int edge, bool lace)
        {
            if (!lace || (edge != 0 && edge != 2)) return bar;
            double extra = Math.Ceiling(32 * scale);
            return new Rect(bar.Left, edge == 0 ? bar.Top - extra : bar.Top, bar.Width, bar.Height + extra);
        }

        // An auto-hidden bar reserves none (or only a couple pixels) of the
        // monitor's work area, even while the user is hovering over it.
        internal static bool Visible(Rect bar, Rect monitor, Rect work, Rect foreground, bool shell = false)
        {
            if (bar.IsEmpty || Math.Min(bar.Width, bar.Height) < 20 || !monitor.Contains(bar)) return false;
            if (!shell && !foreground.IsEmpty && foreground.Contains(monitor)) return false;
            return bar.Bottom <= work.Top + 2 || bar.Top >= work.Bottom - 2 ||
                bar.Right <= work.Left + 2 || bar.Left >= work.Right - 2;
        }

        // Only the opt-in icon mode requests shell IDs. Some IDs are paths,
        // so resolve them locally and retain only a role, never IDs or titles.
        internal readonly struct ButtonInfo
        {
            public readonly Rect Bounds;
            public readonly bool App;
            public readonly bool Identified;
            public readonly string Role;
            public ButtonInfo(Rect bounds, string controlClass, string id = null, ISet<string> native = null)
            {
                Bounds = bounds;
                App = controlClass == "Taskbar.TaskListButtonAutomationPeer";
                Identified = App && !string.IsNullOrEmpty(id);
                Role = Identified ? ShellIconMap.Role(id) : null;
                if (Role != null && native?.Contains(Role) == true) Role = null;
            }
        }

        // These programs can show our .ico directly through their pinned
        // shortcut. Leave that native icon and all its animations uncovered.
        internal static string NativeRole(string location, string storage)
        {
            if (string.IsNullOrEmpty(location) || !location.EndsWith(".ico,0", StringComparison.OrdinalIgnoreCase))
                return null;
            foreach (var palette in Palette.All)
            {
                string prefix = Path.Combine(storage, palette.Key) + Path.DirectorySeparatorChar;
                if (!location.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                string key = location.Substring(prefix.Length, location.Length - prefix.Length - ".ico,0".Length);
                return IconArt.Roles.FirstOrDefault(role => role.Equals(key, StringComparison.OrdinalIgnoreCase));
            }
            return null;
        }

        sealed class NativePins
        {
            readonly HashSet<string> roles = new HashSet<string>();
            long next;

            // Called by the layer's single background probe, never the UI.
            public ISet<string> Read()
            {
                long now = clock.ElapsedMilliseconds;
                if (now < next) return roles;
                next = now + 8000;
                string root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (string.IsNullOrEmpty(root) || root.StartsWith(@"\\", StringComparison.Ordinal)) return roles;
                string directory = Path.Combine(root, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
                string storage = Path.Combine(SchemeManager.UserFolder, "Icons");
                var found = new HashSet<string>();
                bool complete = true;
                try
                {
                    if (Directory.Exists(directory))
                    {
                        foreach (var file in Directory.EnumerateFiles(directory, "*.lnk").Take(128))
                        {
                            try
                            {
                                if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) continue;
                                using (var shortcut = new ShellShortcut(file))
                                {
                                    string icon = shortcut.IconLocation;
                                    string role = NativeRole(icon, storage);
                                    if (role != null && File.Exists(icon.Substring(0, icon.Length - 2))) found.Add(role);
                                }
                            }
                            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is COMException)
                            { complete = false; } // A single unreadable pin must not stop the rest.
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                { complete = false; }
                if (complete) roles.Clear();
                else next = now + 2000;
                roles.UnionWith(found);
                return roles;
            }
        }

        static ButtonInfo[] Buttons(IntPtr taskbar, bool replaceIcons, NativePins pins)
        {
            try
            {
                var native = replaceIcons ? pins.Read() : null;
                var root = AutomationElement.FromHandle(taskbar);
                var request = new CacheRequest { AutomationElementMode = AutomationElementMode.None };
                request.Add(AutomationElement.BoundingRectangleProperty);
                request.Add(AutomationElement.ClassNameProperty);
                if (replaceIcons) request.Add(AutomationElement.AutomationIdProperty);
                var controls = new[] { ControlType.Button, ControlType.SplitButton, ControlType.ListItem,
                    ControlType.TabItem, ControlType.CheckBox, ControlType.RadioButton, ControlType.Edit,
                    ControlType.Text, ControlType.MenuItem, ControlType.ComboBox, ControlType.Hyperlink };
                var filter = new OrCondition(controls.Select(c => (System.Windows.Automation.Condition)new PropertyCondition(
                    AutomationElement.ControlTypeProperty, c)).ToArray());
                using (request.Activate())
                {
                    return root.FindAll(TreeScope.Descendants, filter).Cast<AutomationElement>()
                        .Select(e => new ButtonInfo(e.Cached.BoundingRectangle, e.Cached.ClassName,
                            replaceIcons ? e.Cached.AutomationId : null, native))
                        .Where(b => !b.Bounds.IsEmpty && b.Bounds.Width > 0 && b.Bounds.Height > 0).ToArray();
                }
            }
            catch (Exception) { return Array.Empty<ButtonInfo>(); } // Tray restart or unavailable UI Automation provider.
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

        // Only compact app buttons have a reliable icon center. Labelled or
        // cropped buttons, the tray, Start, Search and the clock stay native.
        internal static (Rect Icon, string Role)[] Slots(Rect bar, double scale, ButtonInfo[] buttons)
        {
            if (bar.Height >= bar.Width || bar.Height < 36 * scale) return Array.Empty<(Rect, string)>();
            var slots = buttons.Where(b => b.App && bar.Contains(b.Bounds) && b.Bounds.Width >= 36 * scale &&
                    b.Bounds.Width <= 64 * scale && b.Bounds.Height >= 32 * scale)
                .Select(b =>
                {
                    var box = b.Bounds;
                    // The drawing has its own transparent inset. Its 28-DIP
                    // canvas covers a 24-DIP circular logo without a backplate.
                    double side = Math.Round(Math.Min(28 * scale, box.Height - 10 * scale));
                    double x = Math.Round(box.Left + (box.Width - side) / 2 - bar.Left);
                    double y = Math.Round(box.Top + (box.Height - side) / 2 - bar.Top);
                    return (Icon: new Rect(x / scale, y / scale, side / scale, side / scale), b.Role);
                })
                .Distinct().OrderBy(slot => slot.Icon.Left).ToArray();
            // The shell can expose both old and new positions during an
            // animation. Wait for the next snapshot instead of mixing icons.
            for (int i = 1; i < slots.Length; i++)
                if (slots[i - 1].Icon.IntersectsWith(slots[i].Icon)) return Array.Empty<(Rect, string)>();
            return slots;
        }

        internal static bool Ready(ButtonInfo[] buttons, (Rect Icon, string Role)[] next, bool icons, bool hadApps = false)
        {
            if (buttons.Length == 0) return false;
            // Start, minimize and taskbar animations can produce a partial
            // tree, duplicate positions or a row with every shell ID missing.
            if (!icons) return buttons.Length >= 2 && (!hadApps || buttons.Any(b => b.App));
            return next.Length > 0 && buttons.Any(b => b.Identified);
        }

        // Start can lift the tray a second time at the end of its opening
        // animation. Reassert our position once after it settles, even if the
        // shell window isn't among the nearest neighbours. No permanent loop.
        internal struct OrderCheck
        {
            long next, settle;
            public bool Due(long now, bool transition, out bool force)
            {
                if (transition) settle = now + 320;
                force = transition || (settle != 0 && now >= settle);
                if (!force && now < next) return false;
                if (force && !transition) settle = 0;
                next = now + (settle != 0 ? 80 : 350);
                return true;
            }
        }

        public static DrawingImage Preview(Palette p, double width = 660, double height = 48, double freeWidth = 0,
            bool replaceIcons = false, bool lace = true)
        {
            double free = Math.Min(width, freeWidth > 0 ? freeWidth : replaceIcons ? width / 2 : width);
            var space = new Rect(0, 0, free, height);
            if (!replaceIcons) return Draw(p, width, height, space, lace: lace);
            var roles = new[] { "explorer", "chrome", "vscode", "edge", "telegram", "steam", "discord" };
            double start = lace ? free + 14 : 8;
            int count = Math.Min(roles.Length, (int)((width - start) / 44));
            start = Math.Max(start, (width - count * 44) / 2 + 6);
            var sample = roles.Take(count).Select((role, i) =>
                (new Rect(start + 2 + i * 44, height / 2 - 14, 28, 28), role)).ToArray();
            return Draw(p, width, height, space, slots: sample, replaceIcons: true, lace: lace);
        }

        internal static DrawingImage Draw(Palette p, double width, double height, Rect space, bool top = false,
            (Rect Icon, string Role)[] slots = null, bool replaceIcons = false, bool lace = true,
            double extra = 0, bool peek = false)
        {
            return Ink.Picture(p, width, height + extra, ink =>
            {
                var dc = ink.Dc;
                bool raised = lace && peek && extra > 0;
                if (raised)
                {
                    // The desktop stays transparent except for the scallops
                    // and the mascot. No copy of the buttons above the tray.
                    dc.PushTransform(new TranslateTransform(0, top ? height : 0));
                    dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, extra)));
                    DrawRim(ink, width, extra, space, !top);
                    if (!space.IsEmpty)
                        DrawKitty(ink, space, top ? 15 : extra - 15, Math.Min(38, height * .84));
                    dc.Pop();
                    dc.Pop();
                }
                dc.PushTransform(new TranslateTransform(0, top ? 0 : extra));
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height)));
                if (lace && !raised) DrawLace(ink, width, height, space, top);
                if (slots != null && replaceIcons)
                    foreach (var slot in slots)
                        if (slot.Role != null)
                            dc.DrawImage(ShellIconMap.Preview(slot.Role, p, (int)Math.Round(slot.Icon.Width)), slot.Icon);
                dc.Pop();
                dc.Pop();
            });
        }

        static void DrawRim(Ink ink, double width, double height, Rect space, bool top)
        {
            var p = ink.P;
            var dc = ink.Dc;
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
                dc.PushOpacity(clear ? .97 : .74);
                dc.PushTransform(new TranslateTransform(x, 0));
                dc.PushTransform(new ScaleTransform(step / 18, (clear ? 1 : .72) * Math.Min(1, height / 40)));
                ink.Path("M-9 0 C-8 9 8 9 9 0", p.Soft, Ink.White, .85);
                ink.Path("M-9 0 Q0 9 9 0Z", p.Main);
                ink.Oval(0, 3.6, 1.15, 1.15, Ink.White);
                dc.Pop(); dc.Pop(); dc.Pop();
            }
            if (top) dc.Pop();
        }

        static void DrawLace(Ink ink, double width, double height, Rect space, bool top)
        {
            var p = ink.P;
            var dc = ink.Dc;
            dc.PushOpacity(.11);
            dc.DrawRectangle(p.Main, null, new Rect(0, 0, width, height));
            dc.Pop();
            DrawRim(ink, width, height, space, top);
            if (space.IsEmpty) return;
            dc.PushOpacity(.19);
            dc.PushOpacityMask(new LinearGradientBrush(new GradientStopCollection {
                new GradientStop(Colors.Transparent, 0), new GradientStop(Colors.White, .24),
                new GradientStop(Colors.White, .76), new GradientStop(Colors.Transparent, 1)
            }, 0));
            dc.DrawRectangle(p.Soft, null, space);
            dc.Pop(); dc.Pop();
            DrawKitty(ink, space, height * (top ? .44 : .56), Math.Min(42, height * .84));
        }

        static void DrawKitty(Ink ink, Rect space, double y, double size)
        {
            var p = ink.P;
            double center = space.Left + space.Width / 2;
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
        }

        sealed class Layer
        {
            public readonly Window Window = new Window();
            readonly Image image = new Image { IsHitTestVisible = false, Stretch = Stretch.Fill };
            readonly NativePins pins = new NativePins();
            Task<ButtonInfo[]> probe;
            (Rect Icon, string Role)[] slots = Array.Empty<(Rect, string)>();
            long nextProbe, freshUntil, earliestProbe, probeExpires, settlingUntil;
            OrderCheck order;
            IntPtr lastForeground, handle;
            Rect probedBar;
            Rect space = Rect.Empty, position = Rect.Empty, surface = Rect.Empty;
            DrawingImage regularArt, menuArt;
            double dpi;
            int edge;
            Palette color;
            bool icons, lace, suspended, hadApps, raised;

            public Layer()
            {
                Companion.Configure(Window, true);
                Window.IsHitTestVisible = false;
                Window.Content = image;
            }

            public bool ProbeReady => !suspended && probe != null && probe.IsCompleted;

            public void Suspend()
            {
                suspended = true;
                if (Window.IsVisible) Window.Hide();
            }

            public void MaintainOrder(IntPtr tray, IntPtr shell, bool transition)
            {
                if (suspended || !Window.IsVisible) return;
                if (!order.Due(clock.ElapsedMilliseconds, transition, out bool force) ||
                    (!force && !Covered(handle, tray, shell, GetWindow))) return;
                const int noMove = 2, noSize = 1, noActivate = 16, noOwnerOrder = 0x200;
                // HWND_TOP raises an already-topmost window within its group.
                // Only request TOPMOST when Windows actually removed the flag.
                const int extended = -20, topmost = 8;
                IntPtr after = (GetWindowLong(handle, extended) & topmost) != 0 ? IntPtr.Zero : new IntPtr(-1);
                SetWindowPos(handle, after, 0, 0, 0, 0, noMove | noSize | noActivate | noOwnerOrder);
            }

            public bool OverApp(Point pointer)
            {
                if (suspended || !position.Contains(pointer)) return false;
                var local = new Point((pointer.X - position.Left) / dpi, (pointer.Y - position.Top) / dpi);
                foreach (var slot in slots)
                    if (Rect.Inflate(slot.Icon, 6, 8).Contains(local)) return true;
                return false;
            }

            // A probe that was already running must never repaint old icons
            // over reordered buttons, even if the tray itself didn't move.
            void Invalidate()
            {
                probedBar = Rect.Empty;
                freshUntil = nextProbe = -1;
                settlingUntil = 0;
                hadApps = false;
            }

            public void BeginDrag()
            {
                Invalidate();
                if (suspended || !Window.IsVisible) return;
                // Only button coordinates are invalid while rearranging pins.
                // Keep the trim and the non-interactive surface in place.
                if (!lace) { Window.Hide(); return; }
                if (slots.Length == 0) return;
                slots = Array.Empty<(Rect, string)>();
                RenderArt(true, raised);
            }

            void RenderArt(bool changed, bool peek)
            {
                if (!changed && raised == peek) return;
                if (changed) regularArt = menuArt = null;
                raised = peek;
                bool vertical = edge == 1 || edge == 3;
                double width = (vertical ? position.Height : position.Width) / dpi;
                double height = (vertical ? position.Width : position.Height) / dpi;
                double extra = (surface.Height - position.Height) / dpi;
                DrawingImage Paint() => Draw(color, width, height, space, edge == 2, slots, icons, lace, extra, peek);
                image.Source = peek ? (menuArt ??= Paint()) : (regularArt ??= Paint());
            }

            public void Update(IntPtr tray, Rect bar, Rect work, double scale, Palette palette,
                bool replaceIcons, bool drawLace, IntPtr foreground, bool transition, bool menuOpen)
            {
                suspended = false;
                bool vertical = bar.Height > bar.Width;
                int orient = vertical ? (bar.Left >= work.Right - 2 ? 3 : 1) : (bar.Top >= work.Bottom - 2 ? 0 : 2);
                bool moved = position != bar || scale != dpi || orient != edge;
                var bounds = SurfaceBounds(bar, scale, orient, drawLace);
                bool resized = bounds != surface;
                if (moved || icons != replaceIcons) Invalidate();
                var available = space;
                var marks = slots;
                long now = clock.ElapsedMilliseconds;
                if (transition && now <= freshUntil)
                {
                    // Ignore the transient automation tree while the shell
                    // changes focus. Re-query immediately after the animation.
                    settlingUntil = now + 360;
                    nextProbe = settlingUntil;
                    probedBar = Rect.Empty;
                }
                if (ProbeReady)
                {
                    if (bar == probedBar && !probe.IsFaulted && now <= probeExpires)
                    {
                        var buttons = probe.Result;
                        var next = replaceIcons ? Slots(bar, scale, buttons) : Array.Empty<(Rect, string)>();
                        if (Ready(buttons, next, replaceIcons, hadApps))
                        {
                            hadApps = buttons.Any(b => b.App);
                            available = Gap(bar, scale, buttons.Select(b => b.Bounds).ToArray());
                            marks = next;
                            // Allow transient UIA failures. Never reuse stale
                            // coordinates after a monitor or mode change.
                            freshUntil = now + 10000;
                        }
                        else nextProbe = Math.Min(nextProbe, now + 500);
                    }
                    probe = null;
                }
                if (now > freshUntil && now >= settlingUntil)
                {
                    available = Rect.Empty;
                    marks = Array.Empty<(Rect, string)>();
                    hadApps = false;
                }
                if (!vertical && probe == null && now >= settlingUntil && (moved || now >= nextProbe ||
                    (foreground != lastForeground && now >= earliestProbe)))
                {
                    lastForeground = foreground;
                    probedBar = bar;
                    probe = Task.Run(() => Buttons(tray, replaceIcons, pins));
                    probeExpires = now + (replaceIcons ? 3000 : 7000);
                    earliestProbe = now + (replaceIcons ? 500 : 1500);
                    nextProbe = now + (replaceIcons ? 1500 : 5000);
                }
                bool changed = moved || color != palette || space != available || !slots.SequenceEqual(marks) ||
                    icons != replaceIcons || lace != drawLace;
                if (changed)
                {
                    slots = marks;
                    icons = replaceIcons;
                    lace = drawLace;
                    image.LayoutTransform = vertical ? new RotateTransform(orient * 90) : Transform.Identity;
                    position = bar;
                    surface = bounds;
                    dpi = scale;
                    edge = orient;
                    space = available;
                    color = palette;
                }
                RenderArt(changed, menuOpen && drawLace && !vertical);
                if (!lace && !slots.Any(s => s.Role != null))
                {
                    if (Window.IsVisible) Window.Hide();
                    return;
                }
                if (resized || moved || !Window.IsVisible)
                {
                    Companion.MoveOverlay(Window, surface);
                    handle = new WindowInteropHelper(Window).Handle;
                }
            }
        }

        internal sealed class DragState
        {
            Point? origin;
            long pressedAt;
            public bool Pressed => origin.HasValue;
            public bool Moving { get; private set; }
            public void Sample(Point pointer, bool down, long now)
            {
                if (!down) { origin = null; Moving = false; return; }
                if (!Pressed) { origin = pointer; pressedAt = now; }
                // A normal click with a small pointer wobble is not a reorder.
                if (now - pressedAt >= 100 && (pointer - origin.Value).LengthSquared >= 16 * 16) Moving = true;
            }
        }

        readonly Dictionary<IntPtr, Layer> layers = new Dictionary<IntPtr, Layer>();
        readonly DragState drag = new DragState();
        readonly Cadence cadence = new Cadence();
        bool closed, replace, decorated, pendingHost, menuOpen;
        Palette current;
        long resume;
        IntPtr active, shell;

        internal enum Check { Idle, Order, Layout }

        internal sealed class Cadence
        {
            long nextOrder, nextLayout;

            public Check Due(long now, bool changed, bool snapshot)
            {
                if (changed || snapshot || now >= nextLayout)
                {
                    nextLayout = now + 500;
                    nextOrder = now + 80;
                    return Check.Layout;
                }
                if (now < nextOrder) return Check.Idle;
                nextOrder = now + 80;
                return Check.Order;
            }
        }

        void CheckDrag()
        {
            bool wasMoving = drag.Moving;
            if (GetCursorPos(out var point))
            {
                var pointer = new Point(point.X, point.Y);
                // Sample only the primary mouse button while over a taskbar
                // app or finishing its drag. No global input hooks.
                bool sample = drag.Pressed;
                if (!sample)
                    foreach (var layer in layers.Values)
                        if (layer.OverApp(pointer)) { sample = true; break; }
                if (sample)
                {
                    const int swapButtons = 23, leftButton = 1, rightButton = 2;
                    int primary = GetSystemMetrics(swapButtons) == 0 ? leftButton : rightButton;
                    drag.Sample(pointer, GetAsyncKeyState(primary) < 0, clock.ElapsedMilliseconds);
                }
            }
            else drag.Sample(default, false, 0);
            if (drag.Moving)
            {
                if (!wasMoving)
                    foreach (var layer in layers.Values) layer.BeginDrag();
                return;
            }
            if (wasMoving) resume = clock.ElapsedMilliseconds + 120;
        }

        // The lightweight z-order check runs for lace alone, even during
        // Explorer move/size. Only icon replacement needs pointer sampling.
        public void Tick(Palette color, bool replaceIcons, bool lace)
        {
            if (closed) return;
            if (color == null || (!replaceIcons && !lace))
            {
                if (current != null) Update(null);
                return;
            }
            if (replaceIcons && replace && layers.Count > 0)
            {
                CheckDrag();
                if (drag.Moving || clock.ElapsedMilliseconds < resume) return;
            }
            var foreground = GetForegroundWindow();
            bool changed = foreground != active || current != color || decorated != lace ||
                replace != replaceIcons || resume != 0;
            bool ready = false;
            foreach (var layer in layers.Values)
                if (layer.ProbeReady) { ready = true; break; }
            switch (cadence.Due(clock.ElapsedMilliseconds, changed, ready))
            {
                case Check.Layout:
                    Refresh(color, replaceIcons, lace, foreground);
                    break;
                case Check.Order:
                    foreach (var pair in layers) pair.Value.MaintainOrder(pair.Key, shell, false);
                    break;
            }
        }

        public void Update(Palette color, bool replaceIcons = false, bool lace = true)
            => Refresh(color, replaceIcons, lace, color == null ? IntPtr.Zero : GetForegroundWindow());

        void Refresh(Palette color, bool replaceIcons, bool lace, IntPtr foreground)
        {
            if (closed) return;
            if (!replaceIcons && !lace) color = null;
            current = color;
            replace = replaceIcons && color != null;
            decorated = lace;
            if (!replace) drag.Sample(default, false, 0);
            resume = 0;
            bool transition = false;
            if (active != foreground || pendingHost)
            {
                bool wasShell = shell != IntPtr.Zero;
                active = foreground;
                // A just-created Start/Search host may not have a readable
                // process yet. Retry at the next layout instead of caching
                // the wrong fullscreen classification until the menu closes.
                var host = IsShell(foreground, out menuOpen);
                pendingHost = !host.HasValue;
                shell = host == true ? foreground : IntPtr.Zero;
                transition = wasShell || shell != IntPtr.Zero;
            }
            if (color == null && layers.Count == 0) return;
            var seen = new HashSet<IntPtr>();
            if (color != null)
            {
                var front = shell == IntPtr.Zero ? Front(foreground) : Rect.Empty;
                var menuScreen = menuOpen ? MonitorFromWindow(foreground, 2) : IntPtr.Zero;
                foreach (string name in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
                {
                    IntPtr hwnd = IntPtr.Zero;
                    while ((hwnd = FindWindowEx(IntPtr.Zero, hwnd, name, null)) != IntPtr.Zero)
                    {
                        var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                        var screen = MonitorFromWindow(hwnd, 0);
                        if (!IsWindowVisible(hwnd) || !GetWindowRect(hwnd, out var bar) ||
                            !GetMonitorInfo(screen, ref info)) continue;
                        var visibleBar = Rect.Intersect(bar.Rect, info.Monitor.Rect);
                        if (!Visible(visibleBar, info.Monitor.Rect, info.Work.Rect, front, shell != IntPtr.Zero))
                        {
                            // Preserve the artwork for an instant return from
                            // fullscreen. A suspended layer never raises itself.
                            if (layers.TryGetValue(hwnd, out var hidden))
                            {
                                hidden.Suspend();
                                seen.Add(hwnd);
                            }
                            continue;
                        }
                        double scale = 1;
                        try { scale = Math.Max(1, GetDpiForWindow(hwnd) / 96d); }
                        catch (EntryPointNotFoundException) { }
                        if (!layers.TryGetValue(hwnd, out var layer)) layers[hwnd] = layer = new Layer();
                        layer.Update(hwnd, visibleBar, info.Work.Rect, scale, color, replace, lace, foreground,
                            transition, menuScreen == screen);
                        layer.MaintainOrder(hwnd, shell, transition);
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
